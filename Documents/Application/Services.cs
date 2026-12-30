using BuildingBlocks.Contracts;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Application;

public interface IDocumentService
{
    Task<UploadResult> UploadAsync(string userId, string fileName, Stream content, long length, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> GetAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public interface IChatService
{
    IAsyncEnumerable<AnswerEvent> AskAsync(AskCommand command, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string? query, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}

public interface IRagClient
{
    IAsyncEnumerable<AnswerEvent> AskAsync(RagAskCommand request, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}
