IF DB_ID(N'IntelligentDocumentQA') IS NULL CREATE DATABASE IntelligentDocumentQA;
GO
USE IntelligentDocumentQA;
GO

IF OBJECT_ID('dbo.Users','U') IS NULL
CREATE TABLE dbo.Users(
    UserId uniqueidentifier NOT NULL PRIMARY KEY,
    FullName nvarchar(200) NOT NULL,
    Email nvarchar(320) NOT NULL,
    PasswordHash varchar(100) NOT NULL,
    PasswordSalt varchar(100) NOT NULL,
    CreatedDate datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
GO
-- Accounts created before this column existed were hashed with 210000 iterations.
IF COL_LENGTH('dbo.Users','PasswordIterations') IS NULL
    ALTER TABLE dbo.Users ADD PasswordIterations int NOT NULL CONSTRAINT DF_Users_PasswordIterations DEFAULT 210000;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='UX_Users_Email' AND object_id=OBJECT_ID('dbo.Users'))
    CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email);
GO

IF OBJECT_ID('dbo.PasswordResetTokens','U') IS NULL
CREATE TABLE dbo.PasswordResetTokens(
    TokenHash binary(32) NOT NULL PRIMARY KEY,
    UserId uniqueidentifier NOT NULL CONSTRAINT FK_PasswordResetTokens_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
    CreatedDate datetime2 NOT NULL,
    ExpiresDate datetime2 NOT NULL,
    INDEX IX_PasswordResetTokens_UserId(UserId));
GO

IF OBJECT_ID('dbo.Documents','U') IS NULL
CREATE TABLE dbo.Documents(
    DocumentId uniqueidentifier NOT NULL PRIMARY KEY,
    UserId nvarchar(200) NOT NULL,
    DocumentName nvarchar(260) NOT NULL,
    FilePath nvarchar(1000) NOT NULL,
    FileType nvarchar(100) NOT NULL,
    ProcessingStatus nvarchar(30) NOT NULL,
    ErrorMessage nvarchar(2000) NULL,
    UploadedDate datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Documents_UserId_UploadedDate' AND object_id=OBJECT_ID('dbo.Documents'))
    CREATE INDEX IX_Documents_UserId_UploadedDate ON dbo.Documents(UserId,UploadedDate DESC);
GO

IF OBJECT_ID('dbo.IngestionJobs','U') IS NULL
CREATE TABLE dbo.IngestionJobs(
    JobId bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    DocumentId uniqueidentifier NOT NULL,
    UserId nvarchar(200) NOT NULL,
    DocumentName nvarchar(260) NOT NULL,
    FilePath nvarchar(1000) NOT NULL,
    Status nvarchar(20) NOT NULL,
    Attempts int NOT NULL DEFAULT 0,
    AvailableAfter datetime2 NOT NULL,
    CreatedDate datetime2 NOT NULL,
    StartedDate datetime2 NULL,
    CompletedDate datetime2 NULL,
    ErrorMessage nvarchar(2000) NULL,
    CONSTRAINT FK_IngestionJobs_Documents FOREIGN KEY(DocumentId) REFERENCES dbo.Documents(DocumentId) ON DELETE CASCADE);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_IngestionJobs_Status_AvailableAfter' AND object_id=OBJECT_ID('dbo.IngestionJobs'))
    CREATE INDEX IX_IngestionJobs_Status_AvailableAfter ON dbo.IngestionJobs(Status,AvailableAfter,CreatedDate);
GO

IF OBJECT_ID('dbo.Conversations','U') IS NULL
CREATE TABLE dbo.Conversations(
    ConversationId uniqueidentifier NOT NULL PRIMARY KEY,
    UserId nvarchar(200) NOT NULL,
    ConversationTitle nvarchar(200) NOT NULL,
    CreatedDate datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
GO
IF OBJECT_ID('dbo.ChatMessages','U') IS NULL
CREATE TABLE dbo.ChatMessages(
    MessageId uniqueidentifier NOT NULL PRIMARY KEY,
    ConversationId uniqueidentifier NOT NULL,
    Question nvarchar(max) NOT NULL,
    Answer nvarchar(max) NOT NULL,
    SourcesJson nvarchar(max) NULL,
    CreatedDate datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ChatMessages_Conversations FOREIGN KEY(ConversationId) REFERENCES dbo.Conversations(ConversationId));
GO
IF COL_LENGTH('dbo.ChatMessages','SourcesJson') IS NULL
    ALTER TABLE dbo.ChatMessages ADD SourcesJson nvarchar(max) NULL;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_ChatMessages_ConversationId_CreatedDate' AND object_id=OBJECT_ID('dbo.ChatMessages'))
    CREATE INDEX IX_ChatMessages_ConversationId_CreatedDate ON dbo.ChatMessages(ConversationId,CreatedDate);
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Conversations_UserId_CreatedDate' AND object_id=OBJECT_ID('dbo.Conversations'))
    CREATE INDEX IX_Conversations_UserId_CreatedDate ON dbo.Conversations(UserId,CreatedDate DESC);
GO

IF OBJECT_ID('dbo.AppLogs','U') IS NULL
CREATE TABLE dbo.AppLogs(
    LogId bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ServiceName nvarchar(100) NOT NULL,
    ExceptionType nvarchar(500) NOT NULL,
    Message nvarchar(max) NOT NULL,
    StackTrace nvarchar(max) NULL,
    RequestPath nvarchar(2048) NOT NULL,
    TraceId nvarchar(100) NOT NULL,
    CreatedDate datetime2 NOT NULL CONSTRAINT DF_AppLogs_CreatedDate DEFAULT SYSUTCDATETIME());
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_AppLogs_ServiceName_CreatedDate' AND object_id=OBJECT_ID('dbo.AppLogs'))
    CREATE INDEX IX_AppLogs_ServiceName_CreatedDate ON dbo.AppLogs(ServiceName,CreatedDate DESC);
GO
