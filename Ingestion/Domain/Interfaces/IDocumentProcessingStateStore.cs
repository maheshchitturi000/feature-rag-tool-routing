namespace Ingestion.Domain;

public interface IDocumentProcessingStateStore
{
    Task<bool> ExistsAsync(Guid documentId, CancellationToken cancellationToken);
    Task SetStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken);
}
