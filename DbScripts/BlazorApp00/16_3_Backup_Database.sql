-- Yeni dosyaya normal FULL yedek.
USE [master];
GO
SET NOCOUNT ON;
IF ISNULL(DB_ID(N'$(Database)'), 0) <= 4
    THROW 50001, 'Select a user database.', 1;

DECLARE @BackupFile nvarchar(4000) = N'/var/opt/mssql/backup/$(BackupFile)';
IF EXISTS (SELECT 1 FROM sys.dm_os_file_exists(@BackupFile) WHERE file_exists = 1)
    THROW 50002, 'Backup file already exists. Run the settings step again.', 1;

BACKUP DATABASE [$(Database)] TO DISK = @BackupFile
    WITH NO_COMPRESSION, CHECKSUM, STATS = 10;
RESTORE VERIFYONLY FROM DISK = @BackupFile WITH FILE = 1, CHECKSUM;
SELECT @BackupFile AS BackupFile;
GO
