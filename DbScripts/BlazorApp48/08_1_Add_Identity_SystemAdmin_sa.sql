USE BlazorApp48
GO

-- BlazorApp48 / ASP.NET Core Identity başlangıç yöneticisi.
-- Application login: a / 1
-- Email: a@mail

USE [BlazorApp48];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
    OR OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
    OR OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
    THROW 50001, N'Önce ApplicationDbContext migration ile Identity tablolarını oluşturun.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @RoleId nvarchar(450);
    DECLARE @UserId nvarchar(450);
    DECLARE @PasswordHash nvarchar(max) = N'AQAAAAIAAYagAAAAEDOrj25MjJwhCxrW3Ocox4eeKXeBrez888H0iaOGfTKmNl08q2cgqwLPUMzj++1KDQ==';

    SELECT @RoleId = Id
    FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedName = N'SYSTEMADMIN';

    IF @RoleId IS NULL
    BEGIN
        SET @RoleId = CONVERT(nvarchar(450), NEWID());
        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
        VALUES (@RoleId, N'SystemAdmin', N'SYSTEMADMIN', CONVERT(nvarchar(36), NEWID()));
    END;

    SELECT TOP (1) @UserId = Id
    FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedUserName IN (N'A', N'1', N'SA')
    ORDER BY CASE WHEN NormalizedUserName = N'A' THEN 0 WHEN NormalizedUserName = N'A' THEN 1 ELSE 2 END;

    IF EXISTS (SELECT 1 FROM dbo.AspNetUsers
               WHERE NormalizedEmail = N'A@MAIL' AND (@UserId IS NULL OR Id <> @UserId))
        THROW 50002, N'a@mail is already used by another account.', 1;

    IF @UserId IS NULL
    BEGIN
        SET @UserId = CONVERT(nvarchar(450), NEWID());
        INSERT INTO dbo.AspNetUsers
            (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
             PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed,
             TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount)
        VALUES
            (@UserId, N'a', N'A', N'a@mail', N'A@MAIL', 1,
             @PasswordHash, CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()), NULL, 0,
             0, NULL, 1, 0);
    END
    ELSE
    BEGIN
        UPDATE dbo.AspNetUsers
        SET UserName = N'a',
            NormalizedUserName = N'A',
            PasswordHash = @PasswordHash,
            Email = N'a@mail',
            NormalizedEmail = N'A@MAIL',
            EmailConfirmed = 1,
            SecurityStamp = CONVERT(nvarchar(36), NEWID()),
            ConcurrencyStamp = CONVERT(nvarchar(36), NEWID()),
            TwoFactorEnabled = 0,
            LockoutEnd = NULL,
            LockoutEnabled = 1,
            AccessFailedCount = 0
        WHERE Id = @UserId;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WITH (UPDLOCK, HOLDLOCK)
                   WHERE UserId = @UserId AND RoleId = @RoleId)
        INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (@UserId, @RoleId);

    COMMIT TRANSACTION;

    SELECT u.UserName, u.Email, r.Name AS RoleName
    FROM dbo.AspNetUsers u
    INNER JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
    INNER JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
    WHERE u.Id = @UserId AND r.Id = @RoleId;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
