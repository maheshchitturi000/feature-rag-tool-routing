namespace Authentication.Application;

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, AuthUser User);
