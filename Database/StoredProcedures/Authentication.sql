USE IntelligentDocumentQA;
GO

CREATE OR ALTER PROCEDURE dbo.Authentication_User_GetByEmail
    @Email nvarchar(320)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FullName, Email, PasswordHash, PasswordSalt, PasswordIterations, CreatedDate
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
    @PasswordIterations int,
    @CreatedDate datetime2
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Users(UserId, FullName, Email, PasswordHash, PasswordSalt, PasswordIterations, CreatedDate)
    VALUES(@UserId, @FullName, @Email, @PasswordHash, @PasswordSalt, @PasswordIterations, @CreatedDate);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Authentication_User_UpdatePassword
    @UserId uniqueidentifier,
    @PasswordHash varchar(100),
    @PasswordSalt varchar(100),
    @PasswordIterations int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET PasswordHash = @PasswordHash, PasswordSalt = @PasswordSalt, PasswordIterations = @PasswordIterations
    WHERE UserId = @UserId;
END;
GO

-- Selects 1 when the token was stored, or 0 when the account got one less than a minute ago.
CREATE OR ALTER PROCEDURE dbo.Authentication_PasswordReset_Create
    @UserId uniqueidentifier,
    @TokenHash binary(32),
    @LifetimeMinutes int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DELETE FROM dbo.PasswordResetTokens WHERE UserId = @UserId AND ExpiresDate <= @Now;

    INSERT INTO dbo.PasswordResetTokens(TokenHash, UserId, CreatedDate, ExpiresDate)
    SELECT @TokenHash, @UserId, @Now, DATEADD(minute, @LifetimeMinutes, @Now)
    WHERE NOT EXISTS(
        SELECT 1 FROM dbo.PasswordResetTokens WITH (UPDLOCK, HOLDLOCK)
        WHERE UserId = @UserId AND CreatedDate > DATEADD(minute, -1, @Now));
    SELECT CONVERT(bit, @@ROWCOUNT);
END;
GO

-- Selects 1 when the password was changed, or 0 when the token is unknown, expired, or already used.
CREATE OR ALTER PROCEDURE dbo.Authentication_PasswordReset_Consume
    @TokenHash binary(32),
    @PasswordHash varchar(100),
    @PasswordSalt varchar(100),
    @PasswordIterations int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Used TABLE(UserId uniqueidentifier);
    BEGIN TRANSACTION;
    DELETE FROM dbo.PasswordResetTokens
    OUTPUT deleted.UserId INTO @Used
    WHERE TokenHash = @TokenHash AND ExpiresDate > SYSUTCDATETIME();

    UPDATE u
    SET PasswordHash = @PasswordHash, PasswordSalt = @PasswordSalt, PasswordIterations = @PasswordIterations
    FROM dbo.Users AS u
    INNER JOIN @Used AS t ON t.UserId = u.UserId;

    -- Any other link sent to this account stops working too.
    DELETE p FROM dbo.PasswordResetTokens AS p INNER JOIN @Used AS t ON t.UserId = p.UserId;
    COMMIT;
    SELECT CONVERT(bit, COUNT(*)) FROM @Used;
END;
GO
