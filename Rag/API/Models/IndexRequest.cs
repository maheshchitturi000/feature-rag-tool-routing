using BuildingBlocks.Contracts;

namespace Rag.Api;

public sealed record IndexRequest(IReadOnlyList<IndexChunk> Chunks);
