namespace Documents.Domain.Entities;

public sealed record ChatMessage(Guid MessageId, Guid ConversationId, string Question, string Answer, string? SourcesJson, DateTime CreatedDate);
