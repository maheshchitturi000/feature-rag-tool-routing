using IntelligentDocumentQA.Domain.Entities;
using IntelligentDocumentQA.Domain.Models;

namespace IntelligentDocumentQA.Domain.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
}

public interface IDocumentRepository
{
    Task AddQueuedAsync(DocumentUpload upload, CancellationToken cancellationToken);
    Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<Document?> FindForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task<bool> DeleteForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken);
    Task SetProcessingStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken);
}

public interface IConversationRepository
{
    Task<Guid> SaveAnswerAsync(string userId, string question, AnswerResult answer, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken);
}

public interface IIngestionQueue
{
    Task<IngestionJob?> ClaimNextAsync(CancellationToken cancellationToken);
    Task CompleteAsync(Guid documentId, CancellationToken cancellationToken);
    Task FailAsync(IngestionJob job, string message, CancellationToken cancellationToken);
}

public interface IDocumentStorage
{
    Task<string> SaveAsync(Guid documentId, string fileName, Stream content, CancellationToken cancellationToken);
    Task DeleteAsync(string path, CancellationToken cancellationToken);
}

