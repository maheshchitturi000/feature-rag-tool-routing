using System.Net;
using System.Net.Mail;
using Authentication.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Authentication.Infrastructure;

/// <summary>Emails the link. In Development without a mail server, writes it to the console instead.</summary>
public sealed class PasswordResetSender(
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<PasswordResetSender> logger) : IPasswordResetSender
{
    private readonly string? _host = configuration["Smtp:Host"];

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_host) || environment.IsDevelopment();

    public async Task SendAsync(string email, string token, int lifetimeMinutes, CancellationToken cancellationToken)
    {
        // The address comes from configuration because the request's Host header can be forged. The token is in the
        // fragment, which browsers do not send to servers or in the Referer header.
        var webUrl = configuration["PasswordReset:WebUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("PasswordReset:WebUrl is missing.");
        var link = $"{webUrl}/reset-password#token={token}";

        if (string.IsNullOrWhiteSpace(_host))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Smtp:Host is missing.");
            logger.LogWarning("No mail server is configured. Password reset link: {Link}", link);
            return;
        }

        var from = configuration["Smtp:From"] ?? throw new InvalidOperationException("Smtp:From is missing.");
        using var message = new MailMessage(new MailAddress(from, "Document Q&A"), new MailAddress(email))
        {
            Subject = "Reset your Document Q&A password",
            Body = $"""
                Someone asked to reset the password for this email address. To choose a new password, open:

                {link}

                The link works once and expires in {lifetimeMinutes} minutes. If you did not ask for this, ignore this email.
                """
        };
        using var client = new SmtpClient(_host, configuration.GetValue("Smtp:Port", 587))
        {
            EnableSsl = configuration.GetValue("Smtp:EnableSsl", true)
        };
        if (configuration["Smtp:User"] is { Length: > 0 } user)
            client.Credentials = new NetworkCredential(user, configuration["Smtp:Password"]);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, timeout.Token);
    }
}
