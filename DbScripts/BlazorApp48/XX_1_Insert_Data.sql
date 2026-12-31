USE BlazorApp48
GO

-- Kaynak projedeki yordam tabanlı örnek veri deseninin belediye uyarlaması.
-- Aynı betik tekrar çalıştırıldığında mevcut örnek kayıtlar çoğaltılmaz.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @UnitValues nvarchar(max);
    DECLARE @UnitResults table
    (
        OperationType int,
        AffectedCount int,
        Message nvarchar(max)
    );

    SELECT @UnitValues =
    (
        SELECT 1 AS OperationType, 0 AS Id, sample.Name
        FROM (VALUES
            (N'Fen İşleri Müdürlüğü'),
            (N'Temizlik İşleri Müdürlüğü'),
            (N'Zabıta Müdürlüğü')
        ) sample(Name)
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM Municipality.ServiceUnit unit
            WHERE unit.Name = sample.Name
        )
        FOR JSON PATH
    );

    IF @UnitValues IS NULL SET @UnitValues = N'[]';

    IF @UnitValues <> N'[]'
    BEGIN
        INSERT INTO @UnitResults (OperationType, AffectedCount, Message)
        EXEC Municipality.Sp_Set_ServiceUnits @Values = @UnitValues;

        IF EXISTS (SELECT 1 FROM @UnitResults WHERE AffectedCount < 0)
            THROW 50001, N'Belediye birimi örnek verileri eklenemedi.', 1;
    END;

    DECLARE @RequestValues nvarchar(max);
    DECLARE @RequestResults table
    (
        OperationType int,
        AffectedCount int,
        Message nvarchar(max)
    );

    SELECT @RequestValues =
    (
        SELECT
            1 AS OperationType,
            0 AS Id,
            sample.Title,
            sample.Description,
            sample.Status,
            unit.Id AS ServiceUnitId
        FROM (VALUES
            (N'Yolda çukur oluşması', N'Mahalle yolundaki çukur araç ve yaya geçişini zorlaştırıyor.', CONVERT(tinyint, 0), N'Fen İşleri Müdürlüğü'),
            (N'Sokak aydınlatmasının çalışmaması', N'Sokak lambası birkaç gündür yanmıyor.', CONVERT(tinyint, 1), N'Fen İşleri Müdürlüğü'),
            (N'Atıkların toplanması', N'Belirtilen noktadaki atıklar temizlendi.', CONVERT(tinyint, 2), N'Temizlik İşleri Müdürlüğü'),
            (N'Kaldırıma araç park edilmesi', N'Kaldırımın araçlar tarafından kapatıldığı bildirildi.', CONVERT(tinyint, 3), N'Zabıta Müdürlüğü')
        ) sample(Title, Description, Status, UnitName)
        CROSS APPLY
        (
            SELECT TOP (1) candidate.Id
            FROM Municipality.ServiceUnit candidate
            WHERE candidate.Name = sample.UnitName
            ORDER BY candidate.Id
        ) unit
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM Municipality.ServiceRequest request
            WHERE request.Title = sample.Title
        )
        FOR JSON PATH
    );

    IF @RequestValues IS NULL SET @RequestValues = N'[]';

    IF @RequestValues <> N'[]'
    BEGIN
        INSERT INTO @RequestResults (OperationType, AffectedCount, Message)
        EXEC Municipality.Sp_Set_Requests @Values = @RequestValues;

        IF EXISTS (SELECT 1 FROM @RequestResults WHERE AffectedCount < 0)
            THROW 50002, N'Talep ve şikâyet örnek verileri eklenemedi.', 1;
    END;

    COMMIT TRANSACTION;

    SELECT
        (SELECT COUNT(*) FROM Municipality.ServiceUnit) AS ServiceUnitCount,
        (SELECT COUNT(*) FROM Municipality.ServiceRequest) AS ServiceRequestCount;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
