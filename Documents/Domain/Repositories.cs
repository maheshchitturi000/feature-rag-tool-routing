using BuildingBlocks.Contracts;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Domain;

public interface IDocumentRepository
{
    Task AddQueuedAsync(DocumentUpload upload, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> FindForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
}

public interface IConversationRepository
{
    Task<Guid> SaveAnswerAsync(string userId, string question, AnswerResult answer, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string query, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}

public interface IDocumentStorage
{
    Task<string> SaveAsync(Guid documentId, string fileName, Stream content, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
