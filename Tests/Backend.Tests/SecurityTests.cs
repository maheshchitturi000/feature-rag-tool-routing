using System.Security.Cryptography;
using Authentication.Application;
using Authentication.Domain;
using BuildingBlocks.Security;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

public sealed class SecurityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("too-short")]
    [InlineData("REPLACE_WITH_32_BYTE_OR_LONGER_DEVELOPMENT_SIGNING_KEY")]
    public void Unsafe_signing_keys_are_rejected(string? key)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:JwtSigningKey"] = key }).Build();
        Assert.Throws<InvalidOperationException>(() => ServiceSecrets.RequireJwtSigningKey(configuration));
    }

    [Fact]
    public async Task Login_accepts_an_old_hash_and_upgrades_it()
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2("correct horse", salt, 210_000, HashAlgorithmName.SHA256, 32);
        var users = new Users(new User(Guid.NewGuid(), "Test", "a@example.com",
            Convert.ToBase64String(hash), Convert.ToBase64String(salt), 210_000, DateTime.UtcNow));
        var service = new AuthService(users, new PasswordHasher(), new Tokens());

        Assert.Null(await service.LoginAsync(new LoginRequest("a@example.com", "wrong password"), CancellationToken.None));
        Assert.Equal(210_000, users.Current.PasswordIterations);

        Assert.NotNull(await service.LoginAsync(new LoginRequest("a@example.com", "correct horse"), CancellationToken.None));
        Assert.Equal(600_000, users.Current.PasswordIterations);

        Assert.NotNull(await service.LoginAsync(new LoginRequest("a@example.com", "correct horse"), CancellationToken.None));
    }

    private sealed class Users(User user) : IUserRepository
    {
        public User Current { get; private set; } = user;
        public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) => Task.FromResult<User?>(Current);
        public Task AddAsync(User added, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdatePasswordAsync(User updated, CancellationToken cancellationToken)
        {
            Current = updated;
            return Task.CompletedTask;
        }
    }

    private sealed class Tokens : ITokenIssuer
    {
        public AuthResponse Issue(User user) => new("token", "Bearer", DateTime.UtcNow, new AuthUser("", "", ""));
    }
}
