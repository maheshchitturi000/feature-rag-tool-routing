using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IntelligentDocumentQA.Authentication.Application;
using IntelligentDocumentQA.Authentication.Models;
using IntelligentDocumentQA.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace IntelligentDocumentQA.Authentication.Security;

public sealed class JwtTokenIssuer(IConfiguration configuration) : ITokenIssuer
{
    public AuthResponse Issue(User user)
    {
        var issuer = configuration["Auth:Issuer"] ?? "IntelligentDocumentQA";
        var audience = configuration["Auth:Audience"] ?? "IntelligentDocumentQA.Web";
        var keyText = configuration["Auth:JwtSigningKey"]
            ?? throw new InvalidOperationException("Auth:JwtSigningKey is missing.");
        if (Encoding.UTF8.GetByteCount(keyText) < 32)
            throw new InvalidOperationException("Auth:JwtSigningKey must be at least 32 bytes.");

        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(configuration.GetValue("Auth:AccessTokenMinutes", 480));
        var token = new JwtSecurityToken(
            issuer,
            audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.FullName)
            ],
            now,
            expiresAt,
            new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText)),
                SecurityAlgorithms.HmacSha256));

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiresAt,
            new AuthUser(user.UserId.ToString(), user.Email, user.FullName));
    }
}
