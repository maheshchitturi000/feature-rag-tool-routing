using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using IntelligentDocumentQA.Authentication.Models;
using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Domain.Entities;

namespace IntelligentDocumentQA.Authentication.Application;

public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);
    bool Verify(string password, string hash, string salt);
}

public interface ITokenIssuer
{
    AuthResponse Issue(User user);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

public sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public (string Hash, string Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string hash, string salt)
    {
        try
        {
            var expected = Convert.FromBase64String(hash);
            var saltBytes = Convert.FromBase64String(salt);
            if (expected.Length != HashSize || saltBytes.Length != SaltSize)
                return false;

            var actual = Rfc2898DeriveBytes.Pbkdf2(
                password, saltBytes, Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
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
            throw new InvalidOperationException("An account with this email already exists.");

        var (hash, salt) = passwords.Hash(password);
        var user = new User(Guid.NewGuid(), fullName, email, hash, salt, DateTime.UtcNow);
        await users.AddAsync(user, cancellationToken);
        return tokens.Issue(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var password = request.Password ?? string.Empty;
        if (email.Length == 0 || password.Length == 0)
            return null;

        var user = await users.FindByEmailAsync(email, cancellationToken);
        return user is not null && passwords.Verify(password, user.PasswordHash, user.PasswordSalt)
            ? tokens.Issue(user)
            : null;
    }
}
