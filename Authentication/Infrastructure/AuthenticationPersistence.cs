using System.Data;
using Authentication.Domain;
using BuildingBlocks.Exceptions;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Authentication.Infrastructure;

public sealed class AuthenticationDbConnectionFactory(IConfiguration configuration)
{
    public SqlConnection Create()
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");
        return new SqlConnection(connectionString);
    }
}

public sealed class SqlUserRepository(AuthenticationDbConnectionFactory connections) : IUserRepository
{
    public async Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            "dbo.Authentication_User_GetByEmail",
            new { Email = email },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        try
        {
            await db.ExecuteAsync(new CommandDefinition(
                "dbo.Authentication_User_Create",
                user,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }

    public async Task UpdatePasswordAsync(User user, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(new CommandDefinition(
            "dbo.Authentication_User_UpdatePassword",
            new { user.UserId, user.PasswordHash, user.PasswordSalt, user.PasswordIterations },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
