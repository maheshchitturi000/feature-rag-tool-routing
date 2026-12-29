using System.Data;
using System.Text.Json;
using BuildingBlocks.Contracts;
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

public sealed class SqlConversationRepository(SqlConnectionFactory connections) : IConversationRepository
{
    public async Task<Guid> SaveAnswerAsync(string userId, string question, AnswerResult answer, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        var sourcesJson = JsonSerializer.Serialize(
            answer.Sources, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return await db.QuerySingleAsync<Guid>(new CommandDefinition(
            "dbo.Conversations_SaveAnswer",
            new
            {
                UserId = userId,
                Question = question,
                Answer = answer.Answer,
                SourcesJson = sourcesJson,
                RequestedConversationId = answer.ConversationId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        var rows = await db.QueryAsync<ConversationSummary>(new CommandDefinition(
            "dbo.Conversations_ListForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<ConversationSearchResult>> SearchAsync(string userId, string query, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        var rows = await db.QueryAsync<ConversationSearchResult>(new CommandDefinition(
            "dbo.Conversations_Search",
            new { UserId = userId, Query = query },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid conversationId, string userId, CancellationToken cancellationToken)
    {
        await using var db = connections.Create();
        var rows = await db.QueryAsync<ChatMessage>(new CommandDefinition(
            "dbo.Conversations_GetMessages",
            new { ConversationId = conversationId, UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.AsList();
    }
}
