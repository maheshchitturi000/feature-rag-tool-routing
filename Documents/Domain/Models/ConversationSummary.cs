namespace Documents.Domain.Models;

public sealed record ConversationSummary(Guid ConversationId, string ConversationTitle, DateTime CreatedDate);
