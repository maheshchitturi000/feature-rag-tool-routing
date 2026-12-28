using System.ComponentModel.DataAnnotations;

namespace Authentication.Application;

public sealed record RegisterRequest(
    [Required, StringLength(200, MinimumLength = 1)] string FullName,
    [Required, EmailAddress, StringLength(320)] string Email,
    [Required, StringLength(128, MinimumLength = 10)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(320)] string Email,
    [Required, StringLength(128, MinimumLength = 1)] string Password);

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, AuthUser User);
public sealed record AuthUser(string UserId, string Email, string FullName);

public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);
    bool Verify(string password, string hash, string salt);
}

public interface ITokenIssuer
{
    AuthResponse Issue(Authentication.Domain.User user);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}
