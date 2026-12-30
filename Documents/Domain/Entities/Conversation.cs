namespace Documents.Domain.Entities;

public sealed record Conversation(Guid ConversationId, string UserId, string ConversationTitle, DateTime CreatedDate);
