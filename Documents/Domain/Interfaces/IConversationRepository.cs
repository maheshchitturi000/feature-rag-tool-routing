using BuildingBlocks.Contracts;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Domain;

public interface IConversationRepository
{
    Task<Guid> SaveAnswerAsync(string userId, string question, AnswerResult answer, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string query, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}
