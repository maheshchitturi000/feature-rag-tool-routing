using Dapper;
using IntelligentDocumentQA.Domain.Abstractions;
using IntelligentDocumentQA.Domain.Entities;
using IntelligentDocumentQA.Domain.Models;
using IntelligentDocumentQA.Infrastructure.Database;
using Microsoft.Data.SqlClient;

namespace IntelligentDocumentQA.Infrastructure.Repositories;

public sealed class UserRepository(IDbConnectionFactory connections) : IUserRepository
{
    public async Task<User?> FindByEmailAsync(string email, CancellationToken ct)
    {
        await using var db = connections.Create();
        return await db.QuerySingleOrDefaultAsync<User>(new CommandDefinition("SELECT UserId,FullName,Email,PasswordHash,PasswordSalt,CreatedDate FROM dbo.Users WHERE Email=@email", new { email }, cancellationToken: ct));
    }
    public async Task AddAsync(User user, CancellationToken ct)
    {
        await using var db = connections.Create();
        try { await db.ExecuteAsync(new CommandDefinition("INSERT INTO dbo.Users(UserId,FullName,Email,PasswordHash,PasswordSalt,CreatedDate) VALUES(@UserId,@FullName,@Email,@PasswordHash,@PasswordSalt,@CreatedDate)", user, cancellationToken: ct)); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { throw new InvalidOperationException("An account with this email already exists.", ex); }
    }
}

public sealed class DocumentRepository(IDbConnectionFactory connections) : IDocumentRepository
{
    public async Task AddQueuedAsync(DocumentUpload upload, CancellationToken ct)
    {
        await using var db = connections.Create(); await db.OpenAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        await db.ExecuteAsync(new CommandDefinition("INSERT INTO dbo.Documents(DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,UploadedDate) VALUES(@DocumentId,@UserId,@DocumentName,@FilePath,@FileType,'Queued',SYSUTCDATETIME())", upload, tx, cancellationToken: ct));
        await db.ExecuteAsync(new CommandDefinition("INSERT INTO dbo.IngestionJobs(DocumentId,UserId,DocumentName,FilePath,Status,Attempts,AvailableAfter,CreatedDate) VALUES(@DocumentId,@UserId,@DocumentName,@FilePath,'Queued',0,SYSUTCDATETIME(),SYSUTCDATETIME())", upload, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
    public async Task<IReadOnlyList<Document>> ListForUserAsync(string userId, CancellationToken ct)
    {
        await using var db=connections.Create(); var rows=await db.QueryAsync<Document>(new CommandDefinition("SELECT DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,ErrorMessage,UploadedDate FROM dbo.Documents WHERE UserId=@userId ORDER BY UploadedDate DESC",new{userId},cancellationToken:ct)); return rows.AsList();
    }
    public async Task<Document?> FindForUserAsync(Guid id,string userId,CancellationToken ct)
    {
        await using var db=connections.Create(); return await db.QuerySingleOrDefaultAsync<Document>(new CommandDefinition("SELECT DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,ErrorMessage,UploadedDate FROM dbo.Documents WHERE DocumentId=@id AND UserId=@userId",new{id,userId},cancellationToken:ct));
    }
    public async Task<bool> DeleteForUserAsync(Guid id,string userId,CancellationToken ct)
    {
        await using var db=connections.Create();await db.OpenAsync(ct);await using var tx=await db.BeginTransactionAsync(ct);
        await db.ExecuteAsync(new CommandDefinition("DELETE FROM dbo.IngestionJobs WHERE DocumentId=@id AND UserId=@userId",new{id,userId},tx,cancellationToken:ct));
        var changed=await db.ExecuteAsync(new CommandDefinition("DELETE FROM dbo.Documents WHERE DocumentId=@id AND UserId=@userId",new{id,userId},tx,cancellationToken:ct));await tx.CommitAsync(ct);return changed>0;
    }
    public async Task SetProcessingStatusAsync(Guid id,string status,string? error,CancellationToken ct)
    {
        await using var db=connections.Create();await db.ExecuteAsync(new CommandDefinition("UPDATE dbo.Documents SET ProcessingStatus=@status,ErrorMessage=@error WHERE DocumentId=@id",new{id,status,error},cancellationToken:ct));
    }
}

public sealed class ConversationRepository(IDbConnectionFactory connections) : IConversationRepository
{
    public async Task<Guid> SaveAnswerAsync(string userId,string question,AnswerResult answer,CancellationToken ct)
    {
        await using var db=connections.Create(); await db.OpenAsync(ct); await using var tx=await db.BeginTransactionAsync(ct);
        var conversation=answer.ConversationId;
        if (conversation is null || !await db.ExecuteScalarAsync<bool>(new CommandDefinition("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Conversations WHERE ConversationId=@conversation AND UserId=@userId) THEN 1 ELSE 0 END",new{conversation,userId},tx,cancellationToken:ct)))
            conversation=Guid.NewGuid();
        await db.ExecuteAsync(new CommandDefinition("IF NOT EXISTS(SELECT 1 FROM dbo.Conversations WHERE ConversationId=@conversation AND UserId=@userId) INSERT INTO dbo.Conversations(ConversationId,UserId,ConversationTitle,CreatedDate) VALUES(@conversation,@userId,@title,SYSUTCDATETIME()); INSERT INTO dbo.ChatMessages(MessageId,ConversationId,Question,Answer,SourcesJson,CreatedDate) VALUES(NEWID(),@conversation,@question,@answer,@sources,SYSUTCDATETIME())",new{conversation,userId,title=question[..Math.Min(80,question.Length)],question,answer=answer.Answer,sources=System.Text.Json.JsonSerializer.Serialize(answer.Sources,new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))},tx,cancellationToken:ct));
        await tx.CommitAsync(ct); return conversation.Value;
    }
    public async Task<IReadOnlyList<ConversationSummary>> ListForUserAsync(string userId,CancellationToken ct)
    {
        await using var db=connections.Create();var rows=await db.QueryAsync<ConversationSummary>(new CommandDefinition("SELECT ConversationId,ConversationTitle,CreatedDate FROM dbo.Conversations WHERE UserId=@userId ORDER BY CreatedDate DESC",new{userId},cancellationToken:ct));return rows.AsList();
    }
    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(Guid id,string userId,CancellationToken ct)
    {
        await using var db=connections.Create();var rows=await db.QueryAsync<ChatMessage>(new CommandDefinition("SELECT m.MessageId,m.ConversationId,m.Question,m.Answer,m.SourcesJson,m.CreatedDate FROM dbo.ChatMessages m INNER JOIN dbo.Conversations c ON c.ConversationId=m.ConversationId WHERE c.ConversationId=@id AND c.UserId=@userId ORDER BY m.CreatedDate",new{id,userId},cancellationToken:ct));return rows.AsList();
    }
}

public sealed class SqlIngestionQueue(IDbConnectionFactory connections) : IIngestionQueue
{
    public async Task<IngestionJob?> ClaimNextAsync(CancellationToken ct)
    {
        await using var db=connections.Create();
        const string sql=";WITH nextJob AS (SELECT TOP(1) * FROM dbo.IngestionJobs WITH (UPDLOCK,READPAST,ROWLOCK) WHERE (Status IN ('Queued','Retry') AND AvailableAfter<=SYSUTCDATETIME()) OR (Status='Processing' AND StartedDate<DATEADD(minute,-15,SYSUTCDATETIME())) ORDER BY CreatedDate) UPDATE nextJob SET Status='Processing',Attempts=Attempts+1,StartedDate=SYSUTCDATETIME() OUTPUT inserted.DocumentId,inserted.UserId,inserted.DocumentName,inserted.FilePath,inserted.Attempts;";
        return await db.QuerySingleOrDefaultAsync<IngestionJob>(new CommandDefinition(sql,cancellationToken:ct));
    }
    public async Task CompleteAsync(Guid id,CancellationToken ct)
    {
        await using var db=connections.Create();await db.ExecuteAsync(new CommandDefinition("UPDATE dbo.IngestionJobs SET Status='Completed',CompletedDate=SYSUTCDATETIME(),ErrorMessage=NULL WHERE DocumentId=@id",new{id},cancellationToken:ct));
    }
    public async Task FailAsync(IngestionJob job,string message,CancellationToken ct)
    {
        var status=job.Attempts>=3?"Failed":"Retry";var delay=(int)Math.Pow(2,job.Attempts);
        await using var db=connections.Create();await db.ExecuteAsync(new CommandDefinition("UPDATE dbo.IngestionJobs SET Status=@status,AvailableAfter=DATEADD(second,@delay,SYSUTCDATETIME()),ErrorMessage=@message WHERE DocumentId=@id; IF @status='Failed' UPDATE dbo.Documents SET ProcessingStatus='Failed',ErrorMessage=@message WHERE DocumentId=@id",new{status,delay,message=message.Length>1900?message[..1900]:message,id=job.DocumentId},cancellationToken:ct));
    }
}

