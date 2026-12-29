using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Security;

public static class InternalApiKey
{
    public const string HeaderName = "X-Internal-Key";

    /// <summary>Rejects every request under /internal that does not carry the shared service key.</summary>
    public static IApplicationBuilder UseInternalApiKey(this IApplicationBuilder app, string key)
    {
        var expected = Encoding.UTF8.GetBytes(key);
        return app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/internal"))
            {
                var supplied = Encoding.UTF8.GetBytes(context.Request.Headers[HeaderName].ToString());
                if (!CryptographicOperations.FixedTimeEquals(supplied, expected))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }
            }

            await next(context);
        });
    }
}
