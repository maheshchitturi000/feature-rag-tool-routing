using System.Text;
using BuildingBlocks.Observability;
using BuildingBlocks.Security;
using Documents.Application;
using Documents.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
var signingKey = ServiceSecrets.RequireJwtSigningKey(builder.Configuration);
ServiceSecrets.RequireInternalApiKey(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddGlobalExceptionHandling("Documents");
builder.Services.AddDocumentsInfrastructure(builder.Configuration);
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200"])
        .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Auth:Issuer"] ?? "IntelligentDocumentQA",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Auth:Audience"] ?? "IntelligentDocumentQA.Web",
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseGlobalExceptionHandling();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { service = "documents", status = "ok" }));
app.MapControllers();
app.Run();
