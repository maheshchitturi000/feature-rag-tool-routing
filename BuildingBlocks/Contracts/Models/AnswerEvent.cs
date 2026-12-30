namespace BuildingBlocks.Contracts;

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
