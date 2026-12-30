namespace Documents.Domain.Models;

public sealed record AskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null);
