using BuildingBlocks.Contracts;

namespace Rag.Application;

public interface IRagService
{
    Task EnsureCollectionAsync(CancellationToken cancellationToken);
    Task IndexAsync(IReadOnlyList<IndexChunk> chunks, CancellationToken cancellationToken);
    IAsyncEnumerable<AnswerEvent> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
