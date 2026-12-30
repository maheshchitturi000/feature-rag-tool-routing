namespace BuildingBlocks.Contracts;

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
