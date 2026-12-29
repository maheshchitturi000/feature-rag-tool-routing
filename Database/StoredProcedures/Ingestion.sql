USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.IngestionJobs_ClaimNext
AS
BEGIN
    SET NOCOUNT ON;
    -- A job whose worker died on its last attempt never reached IngestionJobs_Fail. Keep the limit equal to
    -- the one in SqlIngestionQueue.FailAsync.
    DECLARE @Abandoned TABLE(DocumentId uniqueidentifier);
    DECLARE @Message nvarchar(2000) = N'Processing stopped unexpectedly too many times.';
    UPDATE dbo.IngestionJobs
    SET Status='Failed',ErrorMessage=@Message
    OUTPUT inserted.DocumentId INTO @Abandoned
    WHERE Status='Processing' AND Attempts>=3 AND StartedDate<DATEADD(minute,-15,SYSUTCDATETIME());
    UPDATE d
    SET ProcessingStatus='Failed',ErrorMessage=@Message
    FROM dbo.Documents AS d
    INNER JOIN @Abandoned AS a ON a.DocumentId=d.DocumentId;

    ;WITH NextJob AS
    (
        SELECT TOP(1) *
        FROM dbo.IngestionJobs WITH (UPDLOCK,READPAST,ROWLOCK)
        WHERE ((Status IN ('Queued','Retry') AND AvailableAfter<=SYSUTCDATETIME())
            OR (Status='Processing' AND StartedDate<DATEADD(minute,-15,SYSUTCDATETIME())))
        ORDER BY CreatedDate
    )
    UPDATE NextJob
    SET Status='Processing',Attempts=Attempts+1,StartedDate=SYSUTCDATETIME()
    OUTPUT inserted.DocumentId,inserted.UserId,inserted.DocumentName,inserted.FilePath,inserted.Attempts;
END;
GO

CREATE OR ALTER PROCEDURE dbo.IngestionJobs_Complete
    @DocumentId uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.IngestionJobs
    SET Status='Completed',CompletedDate=SYSUTCDATETIME(),ErrorMessage=NULL
    WHERE DocumentId=@DocumentId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.IngestionJobs_Fail
    @DocumentId uniqueidentifier,
    @Status nvarchar(20),
    @DelaySeconds int,
    @ErrorMessage nvarchar(2000)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.IngestionJobs
    SET Status=@Status,AvailableAfter=DATEADD(second,@DelaySeconds,SYSUTCDATETIME()),ErrorMessage=@ErrorMessage
    WHERE DocumentId=@DocumentId;
    IF @Status='Failed'
        UPDATE dbo.Documents
        SET ProcessingStatus='Failed',ErrorMessage=@ErrorMessage
        WHERE DocumentId=@DocumentId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_Exists
    @DocumentId uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CONVERT(bit, CASE WHEN EXISTS(SELECT 1 FROM dbo.Documents WHERE DocumentId=@DocumentId) THEN 1 ELSE 0 END);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Documents_SetProcessingStatus
    @DocumentId uniqueidentifier,
    @Status nvarchar(30),
    @ErrorMessage nvarchar(2000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Documents
    SET ProcessingStatus=@Status,ErrorMessage=@ErrorMessage
    WHERE DocumentId=@DocumentId;
END;
GO
