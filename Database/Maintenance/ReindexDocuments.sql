USE IntelligentDocumentQA;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
UPDATE dbo.IngestionJobs
SET Status='Queued',Attempts=0,AvailableAfter=SYSUTCDATETIME(),StartedDate=NULL,CompletedDate=NULL,ErrorMessage=NULL
WHERE Status IN ('Completed','Failed');
UPDATE d
SET ProcessingStatus='Queued',ErrorMessage=NULL
FROM dbo.Documents AS d
INNER JOIN dbo.IngestionJobs AS j ON j.DocumentId=d.DocumentId
WHERE j.Status='Queued';
COMMIT TRANSACTION;
GO
