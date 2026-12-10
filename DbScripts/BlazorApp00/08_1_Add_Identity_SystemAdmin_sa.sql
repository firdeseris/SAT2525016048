USE BlazorApp00
GO

-- BlazorApp00 / ASP.NET Core Identity başlangıç yöneticisi.
-- Uygulama girişi: sa / Sa!123
-- E-posta: sa@mail

USE [BlazorApp00];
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
    DECLARE @PasswordHash nvarchar(max) = N'AQAAAAIAAYagAAAAEMN++YYf6bJosXSDBL/4Z5so3By/tlSyZARBB4N7Vh6p5vB6jXnD827Vwv173QzrtA==';

    SELECT @RoleId = Id
    FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedName = N'SYSTEMADMIN';

    IF @RoleId IS NULL
    BEGIN
        SET @RoleId = CONVERT(nvarchar(450), NEWID());
        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
        VALUES (@RoleId, N'SystemAdmin', N'SYSTEMADMIN', CONVERT(nvarchar(36), NEWID()));
    END;

    SELECT @UserId = Id
    FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedUserName = N'SA';

    IF EXISTS (SELECT 1 FROM dbo.AspNetUsers
               WHERE NormalizedEmail = N'SA@MAIL' AND (@UserId IS NULL OR Id <> @UserId))
        THROW 50002, N'sa@mail e-posta adresi başka bir hesapta kullanılıyor.', 1;

    IF @UserId IS NULL
    BEGIN
        SET @UserId = CONVERT(nvarchar(450), NEWID());
        INSERT INTO dbo.AspNetUsers
            (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
             PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed,
             TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount)
        VALUES
            (@UserId, N'sa', N'SA', N'sa@mail', N'SA@MAIL', 1,
             @PasswordHash, CONVERT(nvarchar(36), NEWID()), CONVERT(nvarchar(36), NEWID()), NULL, 0,
             0, NULL, 1, 0);
    END
    ELSE
    BEGIN
        UPDATE dbo.AspNetUsers
        SET PasswordHash = @PasswordHash,
            Email = N'sa@mail',
            NormalizedEmail = N'SA@MAIL',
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
