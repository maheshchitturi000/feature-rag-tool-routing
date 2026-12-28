using IntelligentDocumentQA.Infrastructure.DependencyInjection;
using IntelligentDocumentQA.Services;
using IntelligentDocumentQA.Services.Application;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Services.AddControllers();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddApplicationServices();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IRagService>().EnsureCollectionAsync(CancellationToken.None);
}
app.MapGet("/health", () => Results.Ok(new { service = "rag", status = "ok" }));
app.MapControllers();
app.Run();


