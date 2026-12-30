-- Data dosyalari: hedef 64 MB.
USE [$(Database)];
GO
SET NOCOUNT ON;
IF DB_ID() <= 4
    THROW 50001, 'Select a user database.', 1;

DECLARE @FileID int;
SELECT @FileID = MIN(file_id) FROM sys.database_files WHERE type = 0;
WHILE @FileID IS NOT NULL
BEGIN
    DBCC SHRINKFILE (@FileID, 64) WITH NO_INFOMSGS;
    SELECT @FileID = MIN(file_id) FROM sys.database_files
    WHERE type = 0 AND file_id > @FileID;
END;
SELECT name, size / 128.0 AS SizeMB FROM sys.database_files WHERE type = 0;
GO
