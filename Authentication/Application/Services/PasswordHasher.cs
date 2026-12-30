using System.Security.Cryptography;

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
