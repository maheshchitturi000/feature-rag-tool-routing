namespace Documents.Api;

public sealed record AskRequest(string Question, Guid? ConversationId = null, int? TopK = null);
