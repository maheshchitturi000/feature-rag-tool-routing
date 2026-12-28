namespace Authentication.Domain;

public sealed record User(Guid UserId, string FullName, string Email, string PasswordHash, string PasswordSalt, DateTime CreatedDate);

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
}
