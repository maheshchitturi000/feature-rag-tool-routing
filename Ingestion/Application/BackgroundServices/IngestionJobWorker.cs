using Ingestion.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ingestion.Application;

public sealed class IngestionJobWorker(
    IIngestionQueue queue,
    IServiceScopeFactory scopes,
    ILogger<IngestionJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await queue.ClaimNextAsync(stoppingToken);
                if (job is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                try
                {
                    using var scope = scopes.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<IDocumentIngestionProcessor>();
                    await processor.ProcessAsync(job, stoppingToken);
                    await queue.CompleteAsync(job.DocumentId, stoppingToken);
                }
                // HTTP timeouts are also OperationCanceledExceptions, so test for shutdown rather than the type.
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(exception, "Ingestion failed for {DocumentId}", job.DocumentId);
                    await queue.FailAsync(job, exception.Message, stoppingToken);
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Ingestion worker could not claim a job");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
