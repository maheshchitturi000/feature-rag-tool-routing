namespace Ingestion.Domain;

public sealed record IngestionJob(Guid DocumentId, string UserId, string DocumentName, string FilePath, int Attempts);
