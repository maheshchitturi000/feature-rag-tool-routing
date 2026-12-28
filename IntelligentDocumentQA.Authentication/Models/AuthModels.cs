using System.ComponentModel.DataAnnotations;

namespace IntelligentDocumentQA.Authentication.Models;

public sealed record RegisterRequest(
    [property: Required, StringLength(200, MinimumLength = 1)] string FullName,
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, StringLength(128, MinimumLength = 10)] string Password);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(320)] string Email,
    [property: Required, StringLength(128, MinimumLength = 1)] string Password);

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, AuthUser User);
public sealed record AuthUser(string UserId, string Email, string FullName);
