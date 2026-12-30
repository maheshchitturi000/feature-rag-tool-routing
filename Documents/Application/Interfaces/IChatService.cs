using BuildingBlocks.Contracts;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Application;

public interface IChatService
{
    IAsyncEnumerable<AnswerEvent> AskAsync(AskCommand command, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListConversationsAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string? query, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}
