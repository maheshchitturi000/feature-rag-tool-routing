using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Contracts;
using Ingestion.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Ingestion.Application;

public interface IDocumentIngestionProcessor
{
    Task ProcessAsync(IngestionJob job, CancellationToken cancellationToken);
}

public sealed class DocumentIngestionProcessor(
    IPdfTextExtractor extractor,
    IRagIndexer indexer,
    IDocumentProcessingStateStore documents,
    IConfiguration configuration) : IDocumentIngestionProcessor
{
    private const int BatchSize = 32;

    public async Task ProcessAsync(IngestionJob job, CancellationToken cancellationToken)
    {
        await documents.SetStatusAsync(job.DocumentId, "Processing", null, cancellationToken);
        var pages = await extractor.ExtractAsync(job.FilePath, cancellationToken);
        var size = configuration.GetValue("Chunking:Size", 1000);
        var overlap = configuration.GetValue("Chunking:Overlap", 150);
        if (size <= 0 || overlap < 0 || overlap >= size)
            throw new InvalidOperationException("Chunking overlap must be smaller than size.");

        var chunks = new List<IndexChunk>();
        var index = 0;
        foreach (var page in pages)
        {
            var text = string.Join(' ', page.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            for (var start = 0; start < text.Length; start += size - overlap)
            {
                var body = text.Substring(start, Math.Min(size, text.Length - start));
                if (body.Length < 40)
                    break;

                var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{job.DocumentId}:{index}")).AsSpan(0, 16));
                chunks.Add(new IndexChunk(id, job.DocumentId, job.UserId, job.DocumentName, page.PageNumber, index++, body));
            }
        }

        if (chunks.Count == 0)
            throw new InvalidOperationException("No extractable text found. Scanned PDFs need OCR, which is not included.");

        try
        {
            // A retry or re-index can produce fewer chunks than before, so clear the old ones first.
            await indexer.DeleteDocumentAsync(job.DocumentId, job.UserId, cancellationToken);
            foreach (var batch in chunks.Chunk(BatchSize))
            {
                // The user may delete the document while it is being indexed.
                if (!await documents.ExistsAsync(job.DocumentId, cancellationToken))
                    return;
                await indexer.IndexAsync(batch, cancellationToken);
            }
        }
        finally
        {
            // Runs after a failure too, because earlier batches may already be searchable.
            if (!cancellationToken.IsCancellationRequested
                && !await documents.ExistsAsync(job.DocumentId, cancellationToken))
                await indexer.DeleteDocumentAsync(job.DocumentId, job.UserId, cancellationToken);
        }

        await documents.SetStatusAsync(job.DocumentId, "Ready", null, cancellationToken);
    }
}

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
