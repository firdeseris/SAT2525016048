-- Ayni sunucudaki ayni adli veritabaninin uzerine geri yukle.
USE [master];
GO
SET NOCOUNT ON;
IF ISNULL(DB_ID(N'$(Database)'), 0) <= 4
    THROW 50001, 'Select the existing user database.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'$(Database)' AND state = 0)
    THROW 50002, 'The target database must be ONLINE.', 1;

DECLARE @BackupFile nvarchar(4000) = N'/var/opt/mssql/backup/restore/$(BackupFile)';
DECLARE @AsyncStats bit =
    (SELECT is_auto_update_stats_async_on FROM sys.databases WHERE name = N'$(Database)');
DECLARE @AccessChanged bit = 0;

BEGIN TRY
    RESTORE VERIFYONLY FROM DISK = @BackupFile WITH FILE = 1, CHECKSUM;
    ALTER DATABASE [$(Database)] SET AUTO_UPDATE_STATISTICS_ASYNC OFF;
    SET @AccessChanged = 1;
    ALTER DATABASE [$(Database)] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    RESTORE DATABASE [$(Database)] FROM DISK = @BackupFile
        WITH FILE = 1, REPLACE, RECOVERY, CHECKSUM, STATS = 10;
    ALTER DATABASE [$(Database)] SET MULTI_USER WITH ROLLBACK IMMEDIATE;
    IF @AsyncStats = 1
        ALTER DATABASE [$(Database)] SET AUTO_UPDATE_STATISTICS_ASYNC ON;
    ELSE
        ALTER DATABASE [$(Database)] SET AUTO_UPDATE_STATISTICS_ASYNC OFF;
END TRY
BEGIN CATCH
    IF @AccessChanged = 1 AND EXISTS
        (SELECT 1 FROM sys.databases WHERE name = N'$(Database)' AND state = 0)
    BEGIN
        ALTER DATABASE [$(Database)] SET MULTI_USER WITH ROLLBACK IMMEDIATE;
        IF @AsyncStats = 1
            ALTER DATABASE [$(Database)] SET AUTO_UPDATE_STATISTICS_ASYNC ON;
        ELSE
            ALTER DATABASE [$(Database)] SET AUTO_UPDATE_STATISTICS_ASYNC OFF;
    END;
    THROW;
END CATCH;

DBCC CHECKDB ([$(Database)]) WITH NO_INFOMSGS;
SELECT name, state_desc, user_access_desc
FROM sys.databases WHERE name = N'$(Database)';
GO
