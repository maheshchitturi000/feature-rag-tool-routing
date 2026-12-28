using IntelligentDocumentQA.Infrastructure.DependencyInjection;
using IntelligentDocumentQA.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddApplicationServices();
builder.Services.AddIngestionWorker();

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { service = "ingestion", status = "ok" }));
app.Run();

