using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Data;
using BuildingBlocks.Exceptions;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Observability;

public sealed record GlobalExceptionHandlingOptions(string ServiceName);

public sealed record ApplicationExceptionLog(
    string ServiceName,
    string ExceptionType,
    string Message,
    string? StackTrace,
    string RequestPath,
    string TraceId);

public interface IApplicationExceptionLogWriter
{
    Task WriteAsync(ApplicationExceptionLog entry, CancellationToken cancellationToken);
}

public sealed class SqlApplicationExceptionLogWriter(IConfiguration configuration) : IApplicationExceptionLogWriter
{
    public async Task WriteAsync(ApplicationExceptionLog entry, CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");
        await using var connection = new SqlConnection(connectionString);
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.AppLogs_Write",
            new
            {
                entry.ServiceName,
                entry.ExceptionType,
                entry.Message,
                entry.StackTrace,
                entry.RequestPath,
                entry.TraceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    IApplicationExceptionLogWriter logWriter,
    GlobalExceptionHandlingOptions options,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug(
                "Request was canceled by the client. Service {ServiceName}, TraceId {TraceId}",
                options.ServiceName, context.TraceIdentifier);
        }
        catch (Exception exception)
        {
            var statusCode = exception switch
            {
                ConflictException => StatusCodes.Status409Conflict,
                ArgumentException => StatusCodes.Status400BadRequest,
                HttpRequestException => StatusCodes.Status503ServiceUnavailable,
                OperationCanceledException => StatusCodes.Status504GatewayTimeout,
                _ => StatusCodes.Status500InternalServerError
            };

            var entry = new ApplicationExceptionLog(
                options.ServiceName,
                exception.GetType().FullName ?? exception.GetType().Name,
                exception.Message,
                exception.StackTrace,
                context.Request.Path,
                context.TraceIdentifier);
            try
            {
                await logWriter.WriteAsync(entry, CancellationToken.None);
            }
            catch (Exception loggingException)
            {
                logger.LogError(loggingException,
                    "Failed to persist application exception to dbo.AppLogs for service {ServiceName}. TraceId {TraceId}",
                    options.ServiceName, context.TraceIdentifier);
            }

            logger.LogError(exception,
                "Unhandled request exception. Service {ServiceName}, TraceId {TraceId}",
                options.ServiceName, context.TraceIdentifier);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            var detail = statusCode >= StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : exception.Message;
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode switch
                {
                    StatusCodes.Status400BadRequest => "Request failed",
                    StatusCodes.Status409Conflict => "Conflict",
                    StatusCodes.Status503ServiceUnavailable => "Service unavailable",
                    StatusCodes.Status504GatewayTimeout => "Gateway timeout",
                    _ => "Server error"
                },
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            problem.Extensions["message"] = detail;
            await context.Response.WriteAsJsonAsync(problem, cancellationToken: context.RequestAborted);
        }
    }
}

public static class GlobalExceptionHandlingExtensions
{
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
