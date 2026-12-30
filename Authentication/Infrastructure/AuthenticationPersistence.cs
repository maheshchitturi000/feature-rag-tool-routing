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

public sealed class SqlPasswordResetRepository(AuthenticationDbConnectionFactory connections) : IPasswordResetRepository
{
    public async Task<bool> CreateAsync(
        Guid userId, byte[] tokenHash, int lifetimeMinutes, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.ExecuteScalarAsync<bool>(new CommandDefinition(
            "dbo.Authentication_PasswordReset_Create",
            new { UserId = userId, TokenHash = tokenHash, LifetimeMinutes = lifetimeMinutes },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> ConsumeAsync(
        byte[] tokenHash, string passwordHash, string passwordSalt, int passwordIterations,
        CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.ExecuteScalarAsync<bool>(new CommandDefinition(
            "dbo.Authentication_PasswordReset_Consume",
            new
            {
                TokenHash = tokenHash,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                PasswordIterations = passwordIterations
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
