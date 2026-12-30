-- Log dosyalari: hedef 64 MB. Onceki recovery modeline geri donulur.
USE [master];
GO
SET NOCOUNT ON;
IF ISNULL(DB_ID(N'$(Database)'), 0) <= 4
    THROW 50001, 'Select a user database.', 1;

DECLARE @Recovery nvarchar(60) =
    (SELECT recovery_model_desc FROM sys.databases WHERE name = N'$(Database)');
DECLARE @ResetRecovery nvarchar(max) =
    N'ALTER DATABASE [$(Database)] SET RECOVERY ' + @Recovery + N';';

BEGIN TRY
    ALTER DATABASE [$(Database)] SET RECOVERY SIMPLE;
    USE [$(Database)];
    CHECKPOINT;
    DECLARE @FileID int;
    SELECT @FileID = MIN(file_id) FROM sys.database_files WHERE type = 1;
    WHILE @FileID IS NOT NULL
    BEGIN
        DBCC SHRINKFILE (@FileID, 64) WITH NO_INFOMSGS;
        SELECT @FileID = MIN(file_id) FROM sys.database_files
        WHERE type = 1 AND file_id > @FileID;
    END;
    SELECT name, size / 128.0 AS SizeMB FROM sys.database_files WHERE type = 1;
    USE [master];
    EXEC sys.sp_executesql @ResetRecovery;
END TRY
BEGIN CATCH
    USE [master];
    EXEC sys.sp_executesql @ResetRecovery;
    THROW;
END CATCH;
SELECT name, recovery_model_desc FROM sys.databases WHERE name = N'$(Database)';
GO
