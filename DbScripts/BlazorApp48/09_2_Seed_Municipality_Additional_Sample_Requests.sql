USE BlazorApp48;
GO

-- Additional realistic Turkish municipal requests. Safe to run repeatedly.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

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
            (N'Çınar Mahallesi 42. Sokak’ta bozulan kaldırım', N'Kaldırım taşlarının bir bölümü yerinden çıkmış; özellikle çocuk arabası ve tekerlekli sandalye kullananlar geçmekte zorlanıyor.', CONVERT(tinyint, 0), N'Fen İşleri Müdürlüğü'),
            (N'Atatürk Caddesi’nde tıkanan yağmur suyu ızgarası', N'Yağışta su birikmesini önlemek için belediye binasının karşısındaki ızgaranın temizlenmesi gerekiyor.', CONVERT(tinyint, 1), N'Fen İşleri Müdürlüğü'),
            (N'Yenimahalle çocuk parkında kırık salıncak', N'Parktaki salıncağın oturağı çatlamış ve zincirlerinden biri gevşemiş. Alanın kontrol edilip güvenli hâle getirilmesi isteniyor.', CONVERT(tinyint, 0), N'Fen İşleri Müdürlüğü'),
            (N'Cumhuriyet Meydanı’nda taşan çöp konteynerleri', N'Meydanın kuzey tarafındaki konteynerler dolu. Çevreye yayılan atıkların alınması ve konteynerlerin boşaltılması gerekiyor.', CONVERT(tinyint, 1), N'Temizlik İşleri Müdürlüğü'),
            (N'İstasyon Caddesi’nde çalışmayan sokak lambaları', N'İstasyon Caddesi’nin tren yolu alt geçidine yakın bölümündeki üç lamba birkaç gecedir yanmıyor.', CONVERT(tinyint, 0), N'Fen İşleri Müdürlüğü'),
            (N'Dereboyu Sokak’ta silinen yaya geçidi çizgileri', N'Okul girişine yakın yaya geçidinin çizgileri görünmüyor. Öğrencilerin güvenliği için yol çizgilerinin yenilenmesi talep ediliyor.', CONVERT(tinyint, 1), N'Fen İşleri Müdürlüğü'),
            (N'Sahil yürüyüş yolunda biriken ambalaj atıkları', N'Hafta sonundan sonra bankların çevresinde plastik şişe ve ambalaj atıkları birikti. Güzergâhın temizlenmesi rica ediliyor.', CONVERT(tinyint, 0), N'Temizlik İşleri Müdürlüğü'),
            (N'Kültür Merkezi önünde kaldırıma park eden araçlar', N'Akşam etkinliklerinde araçlar kaldırım ve yaya rampasını kapatıyor. Bölgenin denetlenmesi ve gerekli uyarıların yapılması isteniyor.', CONVERT(tinyint, 1), N'Zabıta Müdürlüğü'),
            (N'Gülistan Mahallesi’nde budanması gereken ağaç dalları', N'Parkın yanındaki ağaçların alçalan dalları kaldırıma ve aydınlatma direğine temas ediyor. Budama ekibinin kontrol etmesi bekleniyor.', CONVERT(tinyint, 0), N'Temizlik İşleri Müdürlüğü'),
            (N'Belediye otobüs durağı çevresindeki bozuk zemin', N'Yenişehir durağının önünde yağış sonrası çamur ve su birikiyor. Yolcu iniş biniş alanının düzenlenmesi gerekiyor.', CONVERT(tinyint, 1), N'Fen İşleri Müdürlüğü'),
            (N'Aşağı Mahalle’de izinsiz dökülen molozlar', N'Boş arsanın kenarına inşaat molozu bırakıldığı bildirildi. Alanın kontrol edilip sorumlular hakkında işlem yapılması talep ediliyor.', CONVERT(tinyint, 3), N'Zabıta Müdürlüğü'),
            (N'Cumhuriyet Meydanı’ndaki çeşmeden su akmaması', N'Meydanın doğu girişindeki çeşme iki gündür çalışmıyor. Su bağlantısının ve musluğun kontrol edilmesi rica ediliyor.', CONVERT(tinyint, 2), N'Fen İşleri Müdürlüğü')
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
            THROW 50002, N'Ek belediye talep örnekleri eklenemedi.', 1;
    END;

    COMMIT TRANSACTION;

    SELECT
        (SELECT COUNT(*) FROM OPENJSON(@RequestValues)) AS NewRequestsAdded,
        (SELECT COUNT(*) FROM Municipality.ServiceRequest) AS ServiceRequestCount;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
