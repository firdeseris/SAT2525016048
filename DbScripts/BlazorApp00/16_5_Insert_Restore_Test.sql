-- Yedek alindiktan sonra, restore oncesinde bir kez calistir.
USE [$(Database)];
GO
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.TestTable') IS NOT NULL
    THROW 50001, N'Test tablosu zaten var. Tablo bulunmayan bir yedekle denemeye baslayin.', 1;

CREATE TABLE dbo.TestTable
(
    Id int IDENTITY(1,1) NOT NULL
);

INSERT INTO dbo.TestTable DEFAULT VALUES;
INSERT INTO dbo.TestTable DEFAULT VALUES;
INSERT INTO dbo.TestTable DEFAULT VALUES;
GO
