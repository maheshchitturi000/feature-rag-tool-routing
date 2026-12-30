using Ingestion.Domain;

namespace Ingestion.Application;

public interface IDocumentIngestionProcessor
{
    Task ProcessAsync(IngestionJob job, CancellationToken cancellationToken);
}
