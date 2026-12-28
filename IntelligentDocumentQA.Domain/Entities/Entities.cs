namespace IntelligentDocumentQA.Domain.Entities;

public sealed record User(Guid UserId, string FullName, string Email, string PasswordHash, string PasswordSalt, DateTime CreatedDate);
public sealed record Document(Guid DocumentId, string UserId, string DocumentName, string FilePath, string FileType, string ProcessingStatus, string? ErrorMessage, DateTime UploadedDate);
public sealed record IngestionJob(Guid DocumentId, string UserId, string DocumentName, string FilePath, int Attempts);
public sealed record Conversation(Guid ConversationId, string UserId, string ConversationTitle, DateTime CreatedDate);
public sealed record ChatMessage(Guid MessageId, Guid ConversationId, string Question, string Answer, string? SourcesJson, DateTime CreatedDate);
