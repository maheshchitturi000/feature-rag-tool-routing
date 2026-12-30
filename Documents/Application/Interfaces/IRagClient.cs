using BuildingBlocks.Contracts;

namespace Documents.Application;

public interface IRagClient
{
    IAsyncEnumerable<AnswerEvent> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
