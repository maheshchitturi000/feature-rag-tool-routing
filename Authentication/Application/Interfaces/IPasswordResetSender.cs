namespace Authentication.Application;

public interface IPasswordResetSender
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string token, int lifetimeMinutes, CancellationToken cancellationToken);
}
