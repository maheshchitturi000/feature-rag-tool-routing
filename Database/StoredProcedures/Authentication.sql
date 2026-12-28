USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.Authentication_User_GetByEmail
    @Email nvarchar(320)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FullName, Email, PasswordHash, PasswordSalt, CreatedDate
    FROM dbo.Users
    WHERE Email = @Email;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Authentication_User_Create
    @UserId uniqueidentifier,
    @FullName nvarchar(200),
    @Email nvarchar(320),
    @PasswordHash varchar(100),
    @PasswordSalt varchar(100),
    @CreatedDate datetime2
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Users(UserId, FullName, Email, PasswordHash, PasswordSalt, CreatedDate)
    VALUES(@UserId, @FullName, @Email, @PasswordHash, @PasswordSalt, @CreatedDate);
END;
GO
