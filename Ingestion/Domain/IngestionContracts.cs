using BuildingBlocks.Contracts;

namespace Ingestion.Domain;

public sealed record IngestionJob(Guid DocumentId, string UserId, string DocumentName, string FilePath, int Attempts);

public interface IIngestionQueue
{
    Task<IngestionJob?> ClaimNextAsync(CancellationToken cancellationToken);
    Task CompleteAsync(Guid documentId, CancellationToken cancellationToken);
    Task FailAsync(IngestionJob job, string message, CancellationToken cancellationToken);
}

public interface IDocumentProcessingStateStore
{
    Task<bool> ExistsAsync(Guid documentId, CancellationToken cancellationToken);
    Task SetStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken);
}

public interface IPdfTextExtractor
{
    Task<IReadOnlyList<PdfPageText>> ExtractAsync(string path, CancellationToken cancellationToken);
}

public sealed record PdfPageText(int PageNumber, string Text);

public interface IRagIndexer
{
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
