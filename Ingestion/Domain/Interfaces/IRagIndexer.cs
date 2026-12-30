using BuildingBlocks.Contracts;

namespace Ingestion.Domain;

public interface IRagIndexer
{
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
