using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Observability;

public static class JsonLines
{
    private static readonly byte[] NewLine = "\n"u8.ToArray();
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Sends each item as one line of JSON as soon as it is available. A failure before the first item is
    /// thrown, so the caller gets a normal error status. After that the status is already sent, so the
    /// failure is recorded and <paramref name="failure"/> becomes the last line.
    /// </summary>
    public static async Task WriteJsonLinesAsync<T>(
        this HttpContext context, IAsyncEnumerable<T> items, T failure, CancellationToken cancellationToken)
    {
        var response = context.Response;
        try
        {
            await foreach (var item in items.WithCancellation(cancellationToken))
            {
                if (!response.HasStarted)
                {
                    response.ContentType = "application/x-ndjson";
                    response.Headers.CacheControl = "no-store";
                    response.Headers["X-Accel-Buffering"] = "no"; // Stops nginx from holding the answer back.
                }
                await WriteAsync(response, item, cancellationToken);
            }
        }
        catch (Exception exception) when (response.HasStarted && !cancellationToken.IsCancellationRequested)
        {
            await context.RecordExceptionAsync(exception);
            await WriteAsync(response, failure, cancellationToken);
        }
    }

    private static async Task WriteAsync<T>(HttpResponse response, T item, CancellationToken cancellationToken)
    {
        await response.Body.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(item, Options), cancellationToken);
        await response.Body.WriteAsync(NewLine, cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
}
