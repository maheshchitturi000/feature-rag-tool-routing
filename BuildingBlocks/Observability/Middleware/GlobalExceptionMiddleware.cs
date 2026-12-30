using Microsoft.AspNetCore.Http;
using BuildingBlocks.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Observability;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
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

            await context.RecordExceptionAsync(exception);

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
