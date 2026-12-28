using BuildingBlocks.Observability;
using Ingestion.Application;
using Ingestion.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Services.AddGlobalExceptionHandling("Ingestion");
builder.Services.AddIngestionInfrastructure(builder.Configuration);
builder.Services.AddIngestionApplication();

var app = builder.Build();
app.UseGlobalExceptionHandling();
app.MapGet("/health", () => Results.Ok(new { service = "ingestion", status = "ok" }));
app.Run();
