namespace Authentication.Application;

public sealed record PasswordHash(string Hash, string Salt, int Iterations);
