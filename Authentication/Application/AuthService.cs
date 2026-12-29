using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Authentication.Domain;
using BuildingBlocks.Exceptions;

namespace Authentication.Application;

public sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public PasswordHash Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return new PasswordHash(Convert.ToBase64String(hash), Convert.ToBase64String(salt), Iterations);
    }

    public bool Verify(string password, PasswordHash stored)
    {
        try
        {
            var expected = Convert.FromBase64String(stored.Hash);
            var saltBytes = Convert.FromBase64String(stored.Salt);
            if (stored.Iterations <= 0 || expected.Length != HashSize || saltBytes.Length != SaltSize)
                return false;

            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password, saltBytes, stored.Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool NeedsRehash(PasswordHash stored) => stored.Iterations < Iterations;
}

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
