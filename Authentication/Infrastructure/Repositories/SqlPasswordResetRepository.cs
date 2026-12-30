using System.Data;
using Authentication.Domain;
using Dapper;

namespace Authentication.Infrastructure;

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
