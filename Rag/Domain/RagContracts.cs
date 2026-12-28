using BuildingBlocks.Contracts;

namespace Rag.Domain;

public sealed record RetrievedChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text, float Score);

public interface IEmbeddingGenerator
{
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken);
}

public interface IAnswerGenerator
{
    Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken);
}

public interface IVectorStore
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task UpsertAsync(IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> vectors, CancellationToken cancellationToken);
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string userId, float[] vector, int limit, float minScore, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
