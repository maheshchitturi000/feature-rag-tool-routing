USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.IngestionJobs_ClaimNext
AS
BEGIN
    SET NOCOUNT ON;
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
