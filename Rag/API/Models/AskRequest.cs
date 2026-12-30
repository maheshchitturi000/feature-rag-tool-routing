using BuildingBlocks.Contracts;

namespace Rag.Api;

public sealed record AskRequest(string UserId, string Question, Guid? ConversationId = null, int? TopK = null, IReadOnlyList<ChatTurn>? History = null);
