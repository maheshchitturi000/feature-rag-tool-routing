namespace Authentication.Domain;

public sealed record User(Guid UserId, string FullName, string Email, string PasswordHash, string PasswordSalt, int PasswordIterations, DateTime CreatedDate);
