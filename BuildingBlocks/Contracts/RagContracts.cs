namespace BuildingBlocks.Contracts;

public sealed record IndexChunk(Guid ChunkId, Guid DocumentId, string UserId, string DocumentName, int PageNumber, int ChunkIndex, string Text);
public sealed record ChatTurn(string Question, string Answer);
public sealed record RagAskCommand(string UserId, string Question, Guid? ConversationId = null, int? TopK = null, IReadOnlyList<ChatTurn>? History = null);
public sealed record AnswerResult(string Answer, IReadOnlyList<SourceReference> Sources, Guid? ConversationId);

/// <summary>
/// One line of a streamed answer. "status" says what is happening, "delta" adds text, and "done" carries the
/// complete answer, which replaces the text so far. "error" ends a stream that had already started.
/// </summary>
public sealed record AnswerEvent(string Type, string? Text = null, AnswerResult? Result = null)
{
    public const string StatusType = "status";
    public const string DeltaType = "delta";
    public const string DoneType = "done";
    public const string ErrorType = "error";

    public static AnswerEvent Status(string text) => new(StatusType, text);
    public static AnswerEvent Delta(string text) => new(DeltaType, text);
    public static AnswerEvent Done(AnswerResult result) => new(DoneType, Result: result);
    public static AnswerEvent Error(string text) => new(ErrorType, text);
}

public sealed record SourceReference(string DocumentName, int? PageNumber, string Excerpt);
