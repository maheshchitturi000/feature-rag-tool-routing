namespace BuildingBlocks.Observability;

public sealed record ApplicationExceptionLog(
    string ServiceName,
    string ExceptionType,
    string Message,
    string? StackTrace,
    string RequestPath,
    string TraceId);
