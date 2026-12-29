using System.Data;
using Dapper;
using Ingestion.Domain;

namespace Ingestion.Infrastructure;

public sealed class SqlIngestionQueue(SqlConnectionFactory connections) : IIngestionQueue
{
    public async Task<IngestionJob?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.QuerySingleOrDefaultAsync<IngestionJob>(new CommandDefinition(
            "dbo.IngestionJobs_ClaimNext",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task CompleteAsync(Guid documentId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(new CommandDefinition(
            "dbo.IngestionJobs_Complete",
            new { DocumentId = documentId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task FailAsync(IngestionJob job, string message, CancellationToken cancellationToken)
    {
        var status = job.Attempts >= 3 ? "Failed" : "Retry";
        var delaySeconds = (int)Math.Pow(2, job.Attempts);
        var safeMessage = message.Length > 1900 ? message[..1900] : message;
        await using var db = connections.Create();
        await db.ExecuteAsync(new CommandDefinition(
            "dbo.IngestionJobs_Fail",
            new
            {
                DocumentId = job.DocumentId,
                Status = status,
                DelaySeconds = delaySeconds,
                ErrorMessage = safeMessage
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}

public sealed class SqlDocumentProcessingStateStore(SqlConnectionFactory connections) : IDocumentProcessingStateStore
{
    public async Task<bool> ExistsAsync(Guid documentId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.ExecuteScalarAsync<bool>(new CommandDefinition(
            "dbo.Documents_Exists",
            new { DocumentId = documentId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task SetStatusAsync(Guid documentId, string status, string? errorMessage, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(new CommandDefinition(
            "dbo.Documents_SetProcessingStatus",
            new { DocumentId = documentId, Status = status, ErrorMessage = errorMessage },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
