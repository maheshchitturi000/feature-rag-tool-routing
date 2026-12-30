using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Authentication.Domain;

namespace Authentication.Application;

public sealed class PasswordResetService(
    IUserRepository users,
    IPasswordResetRepository resets,
    IPasswordHasher passwords,
    IPasswordResetSender sender) : IPasswordResetService
{
    private const int LifetimeMinutes = 30;

    public async Task SendLinkAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null)
            return;

        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        if (await resets.CreateAsync(user.UserId, HashToken(token), LifetimeMinutes, cancellationToken))
            await sender.SendAsync(user.Email, token, LifetimeMinutes, cancellationToken);
    }

    public Task<bool> ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length is < 10 or > 128)
            throw new ArgumentException("Enter a password of 10 to 128 characters.");

        var hashed = passwords.Hash(request.Password);
        return resets.ConsumeAsync(
            HashToken(request.Token), hashed.Hash, hashed.Salt, hashed.Iterations, cancellationToken);
    }

    // Only the hash is stored, so a copy of the database does not contain usable links.
    private static byte[] HashToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
