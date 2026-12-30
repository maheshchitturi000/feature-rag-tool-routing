using System.ComponentModel.DataAnnotations;
using Authentication.Domain;
using BuildingBlocks.Exceptions;

namespace Authentication.Application;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwords,
    ITokenIssuer tokens) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        if (fullName.Length is 0 or > 200
            || email.Length is 0 or > 320
            || !new EmailAddressAttribute().IsValid(email)
            || string.IsNullOrWhiteSpace(password)
            || password.Length is < 10 or > 128)
        {
            throw new ArgumentException("Enter a name, a valid email address, and a password of 10 to 128 characters.");
        }

        if (await users.FindByEmailAsync(email, cancellationToken) is not null)
            throw new ConflictException("An account with this email already exists.");

        var hashed = passwords.Hash(password);
        var user = new User(Guid.NewGuid(), fullName, email, hashed.Hash, hashed.Salt, hashed.Iterations, DateTime.UtcNow);
        await users.AddAsync(user, cancellationToken);
        return tokens.Issue(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var password = request.Password ?? string.Empty;
        if (email.Length == 0 || string.IsNullOrWhiteSpace(password))
            return null;

        var user = await users.FindByEmailAsync(email, cancellationToken);
        if (user is null)
            return null;

        var stored = new PasswordHash(user.PasswordHash, user.PasswordSalt, user.PasswordIterations);
        if (!passwords.Verify(password, stored))
            return null;

        if (passwords.NeedsRehash(stored))
        {
            var upgraded = passwords.Hash(password);
            user = user with
            {
                PasswordHash = upgraded.Hash,
                PasswordSalt = upgraded.Salt,
                PasswordIterations = upgraded.Iterations
            };
            await users.UpdatePasswordAsync(user, cancellationToken);
        }

        return tokens.Issue(user);
    }
}
