using Dapper;
using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Domain.Entities;
using Microsoft.Data.SqlClient;

namespace IntelligentDocumentQA.Authentication.Persistence;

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
            "SELECT UserId, FullName, Email, PasswordHash, PasswordSalt, CreatedDate FROM dbo.Users WHERE Email = @email",
            new { email },
            cancellationToken: cancellationToken));
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        try
        {
            await db.ExecuteAsync(new CommandDefinition(
                "INSERT INTO dbo.Users(UserId, FullName, Email, PasswordHash, PasswordSalt, CreatedDate) VALUES(@UserId, @FullName, @Email, @PasswordHash, @PasswordSalt, @CreatedDate)",
                user,
                cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new InvalidOperationException("An account with this email already exists.", exception);
        }
    }
}
