using System.Threading.Channels;

namespace Authentication.Application;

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
