using System.Security.Cryptography;
using System.Text;
using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Domain.Entities;
using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IntelligentDocumentQA.Services.Background;

public sealed class DocumentIngestionProcessor(IPdfTextExtractor extractor, IRagIndexer indexer, IDocumentRepository documents, IConfiguration config) : IDocumentIngestionProcessor
{
    public async Task ProcessAsync(IngestionJob job, CancellationToken ct)
    {
        await documents.SetProcessingStatusAsync(job.DocumentId, "Processing", null, ct);
        var pages = await extractor.ExtractAsync(job.FilePath, ct);
        var size = config.GetValue("Chunking:Size", 1000);
        var overlap = config.GetValue("Chunking:Overlap", 150);
        if (size <= 0 || overlap < 0 || overlap >= size) throw new InvalidOperationException("Chunking overlap must be smaller than size.");
        var chunks = new List<IndexChunk>(); var index = 0;
        foreach (var page in pages)
        {
            var text = string.Join(' ', page.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            for (var start = 0; start < text.Length; start += size - overlap)
            {
                var body = text.Substring(start, Math.Min(size, text.Length - start));
                if (body.Length < 40) break;
                var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{job.DocumentId}:{index}")).AsSpan(0, 16));
                chunks.Add(new IndexChunk(id, job.DocumentId, job.UserId, job.DocumentName, page.PageNumber, index++, body));
            }
        }
        if (chunks.Count == 0) throw new InvalidOperationException("No extractable text found. Scanned PDFs need OCR, which is not included.");
        await indexer.IndexAsync(chunks, ct);
        await documents.SetProcessingStatusAsync(job.DocumentId, "Ready", null, ct);
    }
}

public sealed class IngestionJobWorker(IIngestionQueue queue, IServiceScopeFactory scopes, ILogger<IngestionJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await queue.ClaimNextAsync(stoppingToken);
                if (job is null) { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); continue; }
                try { using var scope = scopes.CreateScope(); var processor = scope.ServiceProvider.GetRequiredService<IDocumentIngestionProcessor>(); await processor.ProcessAsync(job, stoppingToken); await queue.CompleteAsync(job.DocumentId, stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Ingestion failed for {DocumentId}", job.DocumentId);
                    await queue.FailAsync(job, ex.Message, stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Ingestion worker could not claim a job");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}


