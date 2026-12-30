using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Observability;

public static class GlobalExceptionHandlingExtensions
{
    /// <summary>Writes the exception to the log and to dbo.AppLogs. Never throws.</summary>
    public static async Task RecordExceptionAsync(this HttpContext context, Exception exception)
    {
        var services = context.RequestServices;
        var options = services.GetRequiredService<GlobalExceptionHandlingOptions>();
        var logger = services.GetRequiredService<ILogger<GlobalExceptionMiddleware>>();
        logger.LogError(exception,
            "Unhandled request exception. Service {ServiceName}, TraceId {TraceId}",
            options.ServiceName, context.TraceIdentifier);
        try
        {
            await services.GetRequiredService<IApplicationExceptionLogWriter>().WriteAsync(
                new ApplicationExceptionLog(
                    options.ServiceName,
                    exception.GetType().FullName ?? exception.GetType().Name,
                    exception.Message,
                    exception.StackTrace,
                    context.Request.Path,
                    context.TraceIdentifier),
                CancellationToken.None);
        }
        catch (Exception loggingException)
        {
            logger.LogError(loggingException,
                "Failed to persist application exception to dbo.AppLogs for service {ServiceName}. TraceId {TraceId}",
                options.ServiceName, context.TraceIdentifier);
        }
    }

    public static IServiceCollection AddGlobalExceptionHandling(
        this IServiceCollection services,
        string serviceName)
    {
        services.AddSingleton<IApplicationExceptionLogWriter, SqlApplicationExceptionLogWriter>();
        services.AddSingleton(new GlobalExceptionHandlingOptions(serviceName));
        return services;
    }

    public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder app) =>
        app.UseMiddleware<GlobalExceptionMiddleware>();
}
