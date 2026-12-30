namespace Ingestion.Domain;

public interface IIngestionQueue
{
    Task<IngestionJob?> ClaimNextAsync(CancellationToken cancellationToken);
    Task CompleteAsync(Guid documentId, CancellationToken cancellationToken);
    Task FailAsync(IngestionJob job, string message, CancellationToken cancellationToken);
}
