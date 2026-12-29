namespace BuildingBlocks.Contracts;

public sealed record IndexChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text);
public sealed record ChatTurn(string Question, string Answer);
public sealed record RagAskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null, IReadOnlyList<ChatTurn>? History = null);
public sealed record AnswerResult(string Answer, IReadOnlyList<SourceReference> Sources, Guid? ConversationId);
public sealed record SourceReference(string DocumentName, int? PageNumber, string Excerpt);
