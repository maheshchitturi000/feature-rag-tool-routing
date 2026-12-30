namespace BuildingBlocks.Contracts;

public sealed record RagAskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null, IReadOnlyList<ChatTurn>? History = null);
