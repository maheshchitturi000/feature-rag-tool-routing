using BuildingBlocks.Contracts;

namespace Rag.Domain;

public sealed record RetrievedChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text, float Score);

public interface IEmbeddingGenerator
{
    Task<IReadOnlyList<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken);
    Task<IReadOnlyList<float[]>> EmbedQueriesAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken);
}

public interface IAnswerGenerator
{
    /// <summary>Yields the answer in pieces without model reasoning, or nothing if the model did not finish reasoning.</summary>
    IAsyncEnumerable<string> GenerateAsync(string instructions, IReadOnlyList<ChatTurn> history, string prompt, CancellationToken cancellationToken);
}

public interface IVectorStore
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task UpsertAsync(IReadOnlyList<IndexChunk> chunks, IReadOnlyList<float[]> vectors, CancellationToken cancellationToken);
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string userId, float[] vector, int limit, float minScore, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
