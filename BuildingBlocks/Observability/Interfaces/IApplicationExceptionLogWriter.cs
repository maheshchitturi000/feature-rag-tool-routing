namespace BuildingBlocks.Observability;

public interface IApplicationExceptionLogWriter
{
    Task WriteAsync(ApplicationExceptionLog entry, CancellationToken cancellationToken);
}
