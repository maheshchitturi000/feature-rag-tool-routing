namespace Authentication.Domain;

public sealed record User(Guid UserId, string FullName, string Email, string PasswordHash, string PasswordSalt, int PasswordIterations, DateTime CreatedDate);

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task UpdatePasswordAsync(User user, CancellationToken cancellationToken);
}

public interface IPasswordResetRepository
{
    /// <summary>Returns false when the account was sent a link less than a minute ago.</summary>
    Task<bool> CreateAsync(Guid userId, byte[] tokenHash, int lifetimeMinutes, CancellationToken cancellationToken);

    /// <summary>Uses the token up and changes the password in one step. Returns false for an unknown or expired token.</summary>
    Task<bool> ConsumeAsync(byte[] tokenHash, string passwordHash, string passwordSalt, int passwordIterations, CancellationToken cancellationToken);
}
