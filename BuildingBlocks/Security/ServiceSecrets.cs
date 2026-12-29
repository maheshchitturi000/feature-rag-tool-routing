using System.Text;
using Microsoft.Extensions.Configuration;

namespace BuildingBlocks.Security;

public static class ServiceSecrets
{
    private const int MinimumBytes = 32;

    public static string RequireJwtSigningKey(IConfiguration configuration) =>
        Require(configuration, "Auth:JwtSigningKey");

    public static string RequireInternalApiKey(IConfiguration configuration) =>
        Require(configuration, "InternalApi:Key");

    private static string Require(IConfiguration configuration, string name)
    {
        var value = configuration[name];
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("REPLACE_WITH", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"{name} is not configured. Set it with user secrets or an environment variable; see README.md.");
        if (Encoding.UTF8.GetByteCount(value) < MinimumBytes)
            throw new InvalidOperationException($"{name} must be at least {MinimumBytes} bytes.");
        return value;
    }
}
