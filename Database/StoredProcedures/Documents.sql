USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_AddQueued
    @DocumentId uniqueidentifier,
    @UserId nvarchar(200),
    @DocumentName nvarchar(260),
    @FilePath nvarchar(1000),
    @FileType nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    INSERT INTO dbo.Documents(DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,UploadedDate)
    VALUES(@DocumentId,@UserId,@DocumentName,@FilePath,@FileType,'Queued',SYSUTCDATETIME());
    INSERT INTO dbo.IngestionJobs(DocumentId,UserId,DocumentName,FilePath,Status,Attempts,AvailableAfter,CreatedDate)
    VALUES(@DocumentId,@UserId,@DocumentName,@FilePath,'Queued',0,SYSUTCDATETIME(),SYSUTCDATETIME());
    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_ListForUser
    @UserId nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,ErrorMessage,UploadedDate
    FROM dbo.Documents
    WHERE UserId=@UserId
    ORDER BY UploadedDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_GetForUser
    @DocumentId uniqueidentifier,
    @UserId nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DocumentId,UserId,DocumentName,FilePath,FileType,ProcessingStatus,ErrorMessage,UploadedDate
    FROM dbo.Documents
    WHERE DocumentId=@DocumentId AND UserId=@UserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_DeleteForUser
    @DocumentId uniqueidentifier,
    @UserId nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Documents
    WHERE DocumentId=@DocumentId AND UserId=@UserId;
    SELECT CONVERT(bit, CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Conversations_SaveAnswer
    @UserId nvarchar(200),
    @Question nvarchar(max),
    @Answer nvarchar(max),
    @SourcesJson nvarchar(max),
    @RequestedConversationId uniqueidentifier = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @ConversationId uniqueidentifier = @RequestedConversationId;
    BEGIN TRANSACTION;
    IF @ConversationId IS NULL OR NOT EXISTS(
        SELECT 1 FROM dbo.Conversations WITH (UPDLOCK, HOLDLOCK)
        WHERE ConversationId=@ConversationId AND UserId=@UserId)
        SET @ConversationId = NEWID();

    IF NOT EXISTS(SELECT 1 FROM dbo.Conversations WHERE ConversationId=@ConversationId AND UserId=@UserId)
        INSERT INTO dbo.Conversations(ConversationId,UserId,ConversationTitle,CreatedDate)
        VALUES(@ConversationId,@UserId,LEFT(@Question,80),SYSUTCDATETIME());

    INSERT INTO dbo.ChatMessages(MessageId,ConversationId,Question,Answer,SourcesJson,CreatedDate)
    VALUES(NEWID(),@ConversationId,@Question,@Answer,@SourcesJson,SYSUTCDATETIME());
    COMMIT TRANSACTION;
    SELECT @ConversationId AS ConversationId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Conversations_ListForUser
    @UserId nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ConversationId,ConversationTitle,CreatedDate
    FROM dbo.Conversations
    WHERE UserId=@UserId
    ORDER BY CreatedDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Conversations_GetMessages
    @ConversationId uniqueidentifier,
    @UserId nvarchar(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MessageId,m.ConversationId,m.Question,m.Answer,m.SourcesJson,m.CreatedDate
    FROM dbo.ChatMessages AS m
    INNER JOIN dbo.Conversations AS c ON c.ConversationId=m.ConversationId
    WHERE c.ConversationId=@ConversationId AND c.UserId=@UserId
    ORDER BY m.CreatedDate;
END;
GO
