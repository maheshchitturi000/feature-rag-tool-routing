using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Authentication.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Authentication.Application;

public sealed record ForgotPasswordRequest([Required, EmailAddress, StringLength(320)] string Email);

public sealed record ResetPasswordRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Token,
    [Required, StringLength(128, MinimumLength = 10)] string Password);

public interface IPasswordResetSender
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string token, int lifetimeMinutes, CancellationToken cancellationToken);
}

public interface IPasswordResetService
{
    Task SendLinkAsync(string email, CancellationToken cancellationToken);
    Task<bool> ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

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

/// <summary>
/// Requests are answered before the account is looked up, so neither the reply nor its timing shows
/// whether an email address is registered.
/// </summary>
public sealed class PasswordResetQueue
{
    private readonly Channel<string> _emails = Channel.CreateBounded<string>(
        new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Enqueue(string email) => _emails.Writer.TryWrite(email);
    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken cancellationToken) =>
        _emails.Reader.ReadAllAsync(cancellationToken);
}

public sealed class PasswordResetWorker(
    PasswordResetQueue queue,
    IServiceScopeFactory scopes,
    ILogger<PasswordResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IPasswordResetService>()
                    .SendLinkAsync(email, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "A password reset link could not be sent");
            }
        }
    }
}
