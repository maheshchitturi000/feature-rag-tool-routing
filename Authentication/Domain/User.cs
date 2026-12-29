namespace Authentication.Domain;

public sealed record User(Guid UserId, string FullName, string Email, string PasswordHash, string PasswordSalt, int PasswordIterations, DateTime CreatedDate);

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task UpdatePasswordAsync(User user, CancellationToken cancellationToken);
}
