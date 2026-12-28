using System.Text;
using Authentication.Api;
using Authentication.Application;
using Authentication.Domain;
using Authentication.Infrastructure;
using BuildingBlocks.Observability;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
var signingKey = builder.Configuration["Auth:JwtSigningKey"]
    ?? throw new InvalidOperationException("Auth:JwtSigningKey must be configured.");
if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException("Auth:JwtSigningKey must be at least 32 bytes.");

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = false);
builder.Services.AddGlobalExceptionHandling("Authentication");
builder.Services.AddSingleton<AuthenticationDbConnectionFactory>();
builder.Services.AddScoped<IUserRepository, SqlUserRepository>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenIssuer, JwtTokenIssuer>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"])
        .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseGlobalExceptionHandling();
app.UseCors();
app.MapGet("/health", () => Results.Ok(new { service = "authentication", status = "ok" }));
app.MapControllers();
app.Run();
