USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.AppLogs_Write
    @ServiceName nvarchar(100),
    @ExceptionType nvarchar(500),
    @Message nvarchar(max),
    @StackTrace nvarchar(max) = NULL,
    @RequestPath nvarchar(2048),
    @TraceId nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AppLogs(ServiceName,ExceptionType,Message,StackTrace,RequestPath,TraceId,CreatedDate)
    VALUES(@ServiceName,@ExceptionType,@Message,@StackTrace,@RequestPath,@TraceId,SYSUTCDATETIME());
END;
GO
