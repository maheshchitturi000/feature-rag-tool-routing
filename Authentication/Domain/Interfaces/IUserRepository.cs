namespace Authentication.Domain;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task UpdatePasswordAsync(User user, CancellationToken cancellationToken);
}
