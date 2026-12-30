namespace BuildingBlocks.Contracts;

public sealed record AnswerResult(string Answer, IReadOnlyList<SourceReference> Sources, Guid? ConversationId);
