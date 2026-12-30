USE BlazorApp48
GO

CREATE OR ALTER PROCEDURE Municipality.Sp_Set_ServiceRequest_ImagePath @Values nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    IF ISJSON(@Values)<>1 OR (SELECT COUNT(*) FROM OPENJSON(@Values))<>1
        THROW 50001, N'Tek talep resmi bekleniyor.', 1;
    DECLARE @Id int, @ImagePath nvarchar(1024), @OriginalImagePath nvarchar(1024);
    SELECT @Id=Id,@ImagePath=ImagePath,@OriginalImagePath=OriginalImagePath
    FROM OPENJSON(@Values) WITH(Id int,ImagePath nvarchar(1024),OriginalImagePath nvarchar(1024));
    IF @Id IS NULL OR @Id<=0 THROW 50002, N'Geçersiz talep.', 1;
    IF @ImagePath IS NOT NULL AND (@ImagePath NOT LIKE '/uploads/images/%.png' OR @ImagePath LIKE '%..%')
        THROW 50003, N'Geçersiz resim adresi.', 1;
    UPDATE Municipality.ServiceRequest SET ImagePath=@ImagePath
    WHERE Id=@Id AND (ImagePath=@OriginalImagePath OR (ImagePath IS NULL AND @OriginalImagePath IS NULL));
    DECLARE @Count int=@@ROWCOUNT;
    SELECT 0 OperationType, @Count AffectedCount,
        CASE WHEN @Count=1 THEN N'Resim kaydedildi.' ELSE N'Kayıt değişti; listeyi yenileyin.' END Message;
END;
GO
