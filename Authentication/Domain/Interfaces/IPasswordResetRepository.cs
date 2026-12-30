namespace Authentication.Domain;

public interface IPasswordResetRepository
{
    Task<bool> CreateAsync(Guid userId, byte[] tokenHash, int lifetimeMinutes, CancellationToken cancellationToken);

    Task<bool> ConsumeAsync(byte[] tokenHash, string passwordHash, string passwordSalt, int passwordIterations, CancellationToken cancellationToken);
}
