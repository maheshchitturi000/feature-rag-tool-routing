using BuildingBlocks.Contracts;
using Ingestion.Application;
using Ingestion.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Backend.Tests;

public sealed class IngestionTests
{
    private static readonly IngestionJob Job = new(Guid.NewGuid(), "user", "a.pdf", "a.pdf", 1);

    [Fact]
    public async Task Worker_marks_a_timed_out_job_as_failed_and_keeps_running()
    {
        var queue = new Queue(Job, Job);
        var services = new ServiceCollection()
            .AddScoped<IDocumentIngestionProcessor, TimingOutProcessor>().BuildServiceProvider();
        using var worker = new IngestionJobWorker(
            queue, services.GetRequiredService<IServiceScopeFactory>(), NullLogger<IngestionJobWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await queue.SecondFailure.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(worker.ExecuteTask!.IsCompleted);
        await worker.StopAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Vectors_are_removed_when_the_document_was_deleted_during_indexing(bool indexingFails)
    {
        var indexer = new Indexer(indexingFails);
        var error = await Record.ExceptionAsync(() =>
            Processor(indexer, checksBeforeDelete: 1).ProcessAsync(Job, CancellationToken.None));

        Assert.Equal(indexingFails, error is not null);
        Assert.Equal(["delete", "index", "delete"], indexer.Calls);
    }

    [Fact]
    public async Task Vectors_are_kept_when_the_document_still_exists()
    {
        var indexer = new Indexer(fails: false);
        await Processor(indexer, checksBeforeDelete: int.MaxValue).ProcessAsync(Job, CancellationToken.None);
        Assert.Equal(["delete", "index"], indexer.Calls);
    }

    [Fact]
    public async Task Indexing_stops_at_the_next_batch_after_a_delete()
    {
        var indexer = new Indexer(fails: false);
        await Processor(indexer, checksBeforeDelete: 2, pages: 200).ProcessAsync(Job, CancellationToken.None);
        Assert.Equal(["delete", "index", "index", "delete"], indexer.Calls);
    }

    private static DocumentIngestionProcessor Processor(Indexer indexer, int checksBeforeDelete, int pages = 1) =>
        new(new Extractor(pages), indexer, new States(checksBeforeDelete), new ConfigurationBuilder().Build());

    private sealed class TimingOutProcessor : IDocumentIngestionProcessor
    {
        public Task ProcessAsync(IngestionJob job, CancellationToken cancellationToken) =>
            throw new TaskCanceledException("HttpClient.Timeout", new TimeoutException());
    }

    private sealed class Queue(params IngestionJob[] jobs) : IIngestionQueue
    {
        private int claimed, failed;
        public TaskCompletionSource SecondFailure { get; } = new();
        public Task<IngestionJob?> ClaimNextAsync(CancellationToken cancellationToken) =>
            Task.FromResult(claimed < jobs.Length ? jobs[claimed++] : null);
        public Task CompleteAsync(Guid documentId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task FailAsync(IngestionJob job, string message, CancellationToken cancellationToken)
        {
            if (++failed == 2) SecondFailure.SetResult();
            return Task.CompletedTask;
        }
    }

    private sealed class Extractor(int pages) : IPdfTextExtractor
    {
        public Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PdfPageText>>(
                Enumerable.Range(1, pages).Select(page => new PdfPageText(page, new string('a', 100))).ToArray());
    }

    private sealed class States(int checksBeforeDelete) : IDocumentProcessingStateStore
    {
        private int checks;
        public Task<bool> ExistsAsync(Guid documentId, CancellationToken cancellationToken) => 
            Task.FromResult(checks++ < checksBeforeDelete);
        public Task SetStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class Indexer(bool fails) : IRagIndexer
    {
        public List<string> Calls { get; } = [];
        public Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken)
        {
            Calls.Add("index");
            return fails ? throw new HttpRequestException("second batch failed") : Task.CompletedTask;
        }
        public Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken)
        {
            Calls.Add("delete");
            return Task.CompletedTask;
        }
    }
}
