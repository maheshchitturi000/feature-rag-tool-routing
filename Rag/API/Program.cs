using BuildingBlocks.Observability;
using BuildingBlocks.Security;
using Rag.Application;
using Rag.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
var internalApiKey = ServiceSecrets.RequireInternalApiKey(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddGlobalExceptionHandling("Rag");
builder.Services.AddRagInfrastructure(builder.Configuration);
builder.Services.AddScoped<IRagService, RagService>();

var app = builder.Build();
app.UseGlobalExceptionHandling();
app.UseInternalApiKey(internalApiKey);
using (var scope = app.Services.CreateScope())
{
    try
    {
        await scope.ServiceProvider.GetRequiredService<IRagService>().EnsureCollectionAsync(CancellationToken.None);
    }
    catch (Exception exception)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("RagStartup");
        logger.LogCritical(exception, "Rag startup failed while connecting to Qdrant. TraceId {TraceId}", "startup");
        try
        {
            await scope.ServiceProvider.GetRequiredService<IApplicationExceptionLogWriter>().WriteAsync(
                new ApplicationExceptionLog("Rag", exception.GetType().FullName ?? exception.GetType().Name, exception.Message, exception.StackTrace, "/startup", "startup"),
                CancellationToken.None);
        }
        catch (Exception loggingException)
        {
            logger.LogError(loggingException, "Failed to persist Rag startup exception to dbo.AppLogs.");
        }
        throw;
    }
}
app.MapGet("/health", () => Results.Ok(new { service = "rag", status = "ok" }));
app.MapControllers();
app.Run();
