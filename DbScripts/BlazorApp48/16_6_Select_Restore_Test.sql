-- Restore oncesinde ve sonrasinda ayni sorguyu calistir.
USE [$(Database)];
GO
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.TestTable', N'U') IS NULL
    PRINT N'Test tablosu bulunamadı.';
ELSE
    EXEC sys.sp_executesql N'SELECT * FROM dbo.TestTable;';
GO
