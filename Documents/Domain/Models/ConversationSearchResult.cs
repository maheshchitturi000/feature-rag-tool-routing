namespace Documents.Domain.Models;

public sealed record ConversationSearchResult(Guid ConversationId, string ConversationTitle, DateTime CreatedDate, string Snippet);
