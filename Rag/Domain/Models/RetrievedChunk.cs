namespace Rag.Domain;

public sealed record RetrievedChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text, float Score);
