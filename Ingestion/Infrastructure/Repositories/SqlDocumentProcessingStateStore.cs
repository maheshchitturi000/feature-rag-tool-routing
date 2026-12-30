using System.Data;
using Dapper;
using Ingestion.Domain;

namespace Ingestion.Infrastructure;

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
