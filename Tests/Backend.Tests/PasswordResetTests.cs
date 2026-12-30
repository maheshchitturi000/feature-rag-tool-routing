using Authentication.Application;
using Authentication.Domain;

namespace Backend.Tests;

public sealed class PasswordResetTests
{
    private readonly Store _store = new();
    private readonly Sender _sender = new();
    private PasswordResetService Service => new(_store, _store, new PasswordHasher(), _sender);

    [Fact]
    public async Task Emailed_token_changes_the_password_once_and_is_stored_only_as_a_hash()
    {
        await Service.SendLinkAsync(" A@Example.com ", CancellationToken.None);
        var token = Assert.Single(_sender.Tokens);
        Assert.NotEqual(token, System.Text.Encoding.UTF8.GetString(_store.TokenHash!));

        Assert.True(await Service.ResetAsync(new(token, "a new password"), CancellationToken.None));
        Assert.True(new PasswordHasher().Verify("a new password", _store.Password!));
        Assert.False(await Service.ResetAsync(new(token, "another password"), CancellationToken.None));
    }

    [Fact]
    public async Task Nothing_is_sent_for_an_unknown_email_or_a_repeated_request()
    {
        await Service.SendLinkAsync("nobody@example.com", CancellationToken.None);
        Assert.Empty(_sender.Tokens);

        await Service.SendLinkAsync("a@example.com", CancellationToken.None);
        await Service.SendLinkAsync("a@example.com", CancellationToken.None);
        Assert.Single(_sender.Tokens);
    }

    [Fact]
    public async Task Wrong_token_or_short_password_changes_nothing()
    {
        await Service.SendLinkAsync("a@example.com", CancellationToken.None);
        Assert.False(await Service.ResetAsync(new("wrong", "a new password"), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service.ResetAsync(new(_sender.Tokens[0], "short"), CancellationToken.None));
        Assert.Null(_store.Password);
        Assert.NotNull(_store.TokenHash);
    }

    private sealed class Sender : IPasswordResetSender
    {
        public List<string> Tokens { get; } = [];
        public bool IsConfigured => true;
        public Task SendAsync(string email, string token, int lifetimeMinutes, CancellationToken cancellationToken)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }
    }

    private sealed class Store : IUserRepository, IPasswordResetRepository
    {
        public byte[]? TokenHash { get; private set; }
        public PasswordHash? Password { get; private set; }

        public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(email == "a@example.com"
                ? new User(Guid.NewGuid(), "Test", email, "", "", 1, DateTime.UtcNow)
                : null);

        public Task<bool> CreateAsync(Guid userId, byte[] tokenHash, int lifetimeMinutes, CancellationToken cancellationToken)
        {
            if (TokenHash is not null) return Task.FromResult(false);
            TokenHash = tokenHash;
            return Task.FromResult(true);
        }

        public Task<bool> ConsumeAsync(
            byte[] tokenHash, string passwordHash, string passwordSalt, int passwordIterations,
            CancellationToken cancellationToken)
        {
            if (TokenHash is null || !TokenHash.SequenceEqual(tokenHash)) return Task.FromResult(false);
            TokenHash = null;
            Password = new PasswordHash(passwordHash, passwordSalt, passwordIterations);
            return Task.FromResult(true);
        }

        public Task AddAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdatePasswordAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
