using System.Data;
using Dapper;
using Documents.Domain;
using Documents.Domain.Entities;
using Documents.Domain.Models;

namespace Documents.Infrastructure;

public sealed class SqlDocumentRepository(SqlConnectionFactory connections) : IDocumentRepository
{
    public async Task AddQueuedAsync(DocumentUpload upload, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        await db.ExecuteAsync(new CommandDefinition(
            "dbo.Documents_AddQueued",
            upload,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        var rows = await db.QueryAsync<Document>(new CommandDefinition(
            "dbo.Documents_ListForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<Document?> FindForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.QuerySingleOrDefaultAsync<Document>(new CommandDefinition(
            "dbo.Documents_GetForUser",
            new { DocumentId = documentId, UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> DeleteForUserAsync(Guid documentId, string userId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        return await db.ExecuteScalarAsync<bool>(new CommandDefinition(
            "dbo.Documents_DeleteForUser",
            new { DocumentId = documentId, UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
