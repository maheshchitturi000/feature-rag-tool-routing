namespace BuildingBlocks.Contracts;

public sealed record IndexChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text);
