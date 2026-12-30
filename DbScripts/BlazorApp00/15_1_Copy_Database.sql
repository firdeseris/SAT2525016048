/*
15-1 Docker yönergesi - B veritabanı hazırlığı (Adım-06).
BlazorApp00 veritabanını, verileriyle birlikte aynı SQL Server üzerinde BlazorApp00B olarak çoğaltır.
SQL Server 2019+ içindir; sorgu düzenleyicisinde dosyanın tamamını çalıştır.
Yalnızca aşağıdaki kaynak/hedef adlarını ve gerekirse klasör ayarlarını değiştir.

- Mevcut hedef veritabanının üzerine yazılmaz; kaynak değiştirilmez/silinmez.
- Veritabanı içindeki tablolar, veriler, anahtarlar, indeksler, yordamlar,
  görünümler, fonksiyonlar, tetikleyiciler, kullanıcılar ve migration geçmişi taşınır.
- Sunucu login'leri, SQL Agent işleri ve uygulamanın Files klasörleri bu kopyaya dahil değildir.
- Klasörler SQL Server'ın çalıştığı makine/container üzerindedir; sorgu aracının
  çalıştığı bilgisayardaki yollar değildir. Klasörler mevcut ve SQL Server servis
  hesabı tarafından yazılabilir olmalıdır. Yedek ve yeni veritabanı için disk alanı gerekir.
- Kaynakta bekleyen işlemler varsa önce tamamla. Kopya yedekleme anındaki verileri içerir;
  sonraki kaynak değişiklikleri hedefe kendiliğinden aktarılmaz.
- Yedek dosyası işlem sonunda korunur. Hata oluşursa hedefi otomatik silme veya
  üzerine yazma yapılmaz; SQL Server hatasını incele.

Yönetici (sysadmin) bağlantısıyla, açık bir transaction dışında çalıştır.
Kaynak: https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/restore-a-database-to-a-new-location-sql-server
*/
USE [master];
GO
SET NOCOUNT ON;

DECLARE @SourceDatabase sysname = N'BlazorApp00';
DECLARE @TargetDatabase sysname = N'BlazorApp00B';

-- NULL: SQL Server'ın varsayılan klasörünü kullan. Gerekirse sunucuya ait yolu yaz.
-- Linux/container örneği: N'/var/opt/mssql/data/'
-- Windows örneği: N'C:\SQLData\'
DECLARE @BackupDirectory nvarchar(4000) = NULL;
DECLARE @DataDirectory nvarchar(4000) = NULL;
DECLARE @LogDirectory nvarchar(4000) = NULL;

IF @@TRANCOUNT <> 0 OR (2 & @@OPTIONS) = 2
    THROW 50001, N'Açık/örtük transaction olmadan, yeni bir sorgu oturumunda çalıştırın.', 1;

IF ISNULL(IS_SRVROLEMEMBER(N'sysadmin'), 0) <> 1
    THROW 50002, N'Bu çoğaltma betiğini sysadmin yetkili bir bağlantıyla çalıştırın.', 1;

IF CONVERT(int, SERVERPROPERTY(N'ProductMajorVersion')) < 15
    THROW 50003, N'Bu betik SQL Server 2019 veya üzeri için hazırlanmıştır.', 1;

IF NULLIF(LTRIM(RTRIM(@SourceDatabase)), N'') IS NULL
    OR NULLIF(LTRIM(RTRIM(@TargetDatabase)), N'') IS NULL
    THROW 50004, N'Kaynak ve hedef veritabanı adları boş olamaz.', 1;

IF DB_ID(@SourceDatabase) IS NULL OR DB_ID(@SourceDatabase) <= 4
    THROW 50005, N'Kaynak kullanıcı veritabanı bulunamadı; kaynak adını kontrol edin.', 1;

IF DB_ID(@TargetDatabase) IS NOT NULL
    THROW 50006, N'Hedef veritabanı zaten var. Üzerine yazılmadı; başka bir hedef adı seçin.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = @SourceDatabase AND state = 0 AND source_database_id IS NULL)
    THROW 50007, N'Kaynak veritabanı çevrimiçi olmalı ve snapshot olmamalıdır.', 1;

SELECT
    @BackupDirectory = COALESCE(NULLIF(@BackupDirectory, N''), CONVERT(nvarchar(4000), SERVERPROPERTY(N'InstanceDefaultBackupPath'))),
    @DataDirectory = COALESCE(NULLIF(@DataDirectory, N''), CONVERT(nvarchar(4000), SERVERPROPERTY(N'InstanceDefaultDataPath'))),
    @LogDirectory = COALESCE(NULLIF(@LogDirectory, N''), CONVERT(nvarchar(4000), SERVERPROPERTY(N'InstanceDefaultLogPath')));

IF NULLIF(@BackupDirectory, N'') IS NULL OR NULLIF(@DataDirectory, N'') IS NULL OR NULLIF(@LogDirectory, N'') IS NULL
    THROW 50008, N'Varsayılan klasör okunamadı; BackupDirectory, DataDirectory ve LogDirectory değerlerini elle girin.', 1;

-- Her klasörün kendi yol ayırıcısını kullan; Windows ve Linux yolları desteklenir.
IF RIGHT(@BackupDirectory, 1) NOT IN (N'/', N'\')
    SET @BackupDirectory += CASE WHEN CHARINDEX(N'/', @BackupDirectory) > 0 THEN N'/' ELSE N'\' END;
IF RIGHT(@DataDirectory, 1) NOT IN (N'/', N'\')
    SET @DataDirectory += CASE WHEN CHARINDEX(N'/', @DataDirectory) > 0 THEN N'/' ELSE N'\' END;
IF RIGHT(@LogDirectory, 1) NOT IN (N'/', N'\')
    SET @LogDirectory += CASE WHEN CHARINDEX(N'/', @LogDirectory) > 0 THEN N'/' ELSE N'\' END;

-- Adlarda yol karakterleri olsa bile fiziksel dosya adı güvenlidir; var olan dosyalar kullanılmaz.
DECLARE @FilePrefix nvarchar(64) = N'DbClone_' + REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N'');
DECLARE @BackupFile nvarchar(4000) = @BackupDirectory + @FilePrefix + N'.bak';

IF LEN(@BackupFile) > 260 OR LEN(@DataDirectory) + LEN(@FilePrefix) + 32 > 260
    OR LEN(@LogDirectory) + LEN(@FilePrefix) + 32 > 260
    THROW 50009, N'Dosya yolu çok uzun; daha kısa sunucu klasörleri seçin.', 1;

BEGIN TRY
    -- COPY_ONLY mevcut diferansiyel yedek temelini değiştirmez.
    -- Benzersiz dosya adı kullanıldığı için FORMAT/INIT ile başka bir yedek silinmez.
    BACKUP DATABASE @SourceDatabase
        TO DISK = @BackupFile
        WITH COPY_ONLY, CHECKSUM, STATS = 10;

    -- Mantıksal adları tahmin etme; veri/log/FILESTREAM dosyalarının tümünü yedekten oku.
    DECLARE @BackupFiles table
    (
        LogicalName nvarchar(128),
        PhysicalName nvarchar(260),
        [Type] char(1),
        FileGroupName nvarchar(128),
        Size numeric(20, 0),
        MaxSize numeric(20, 0),
        FileID bigint,
        CreateLSN numeric(25, 0),
        DropLSN numeric(25, 0),
        UniqueID uniqueidentifier,
        ReadOnlyLSN numeric(25, 0),
        ReadWriteLSN numeric(25, 0),
        BackupSizeInBytes bigint,
        SourceBlockSize int,
        FileGroupID int,
        LogGroupGUID uniqueidentifier,
        DifferentialBaseLSN numeric(25, 0),
        DifferentialBaseGUID uniqueidentifier,
        IsReadOnly bit,
        IsPresent bit,
        TDEThumbprint varbinary(32),
        SnapshotURL nvarchar(360)
    );

    INSERT INTO @BackupFiles
    EXEC sys.sp_executesql
        N'RESTORE FILELISTONLY FROM DISK = @Path WITH FILE = 1;',
        N'@Path nvarchar(4000)',
        @Path = @BackupFile;

    IF NOT EXISTS (SELECT 1 FROM @BackupFiles)
        OR EXISTS (SELECT 1 FROM @BackupFiles WHERE IsPresent = 0 OR [Type] NOT IN ('D', 'L', 'S', 'F'))
        THROW 50010, N'Yedek bütün dosyaları içermiyor veya desteklenmeyen bir dosya türü var.', 1;

    DECLARE @TargetFiles table
    (
        FileID bigint,
        LogicalName nvarchar(128),
        [Type] char(1),
        TargetPath nvarchar(4000)
    );

    INSERT INTO @TargetFiles (FileID, LogicalName, [Type], TargetPath)
    SELECT FileID, LogicalName, [Type],
        CASE WHEN [Type] = 'L' THEN @LogDirectory ELSE @DataDirectory END
        + @FilePrefix + N'_' + CONVERT(nvarchar(20), FileID)
        + CASE
            WHEN [Type] = 'L' THEN N'.ldf'
            WHEN [Type] = 'D' AND FileID = 1 THEN N'.mdf'
            WHEN [Type] = 'D' THEN N'.ndf'
            ELSE N'_container'
          END
    FROM @BackupFiles;

    DECLARE @Moves nvarchar(max);
    SELECT @Moves = (
        SELECT N', MOVE N' + QUOTENAME(LogicalName, N'''')
            + N' TO N''' + REPLACE(TargetPath, N'''', N'''''') + N''''
        FROM @TargetFiles
        ORDER BY FileID
        FOR XML PATH(N''), TYPE
    ).value(N'.', N'nvarchar(max)');

    -- Aynı MOVE seçenekleriyle dosya çakışmalarını ve yedeğin okunabilirliğini önceden denetle.
    DECLARE @Sql nvarchar(max) =
        N'RESTORE VERIFYONLY FROM DISK = @Path WITH FILE = 1, CHECKSUM' + @Moves + N';';
    EXEC sys.sp_executesql @Sql, N'@Path nvarchar(4000)', @Path = @BackupFile;

    -- Yedek alınırken başka bir oturum hedefi oluşturmuş olabilir; tekrar denetle.
    IF DB_ID(@TargetDatabase) IS NOT NULL
        THROW 50011, N'Hedef veritabanı işlem sırasında oluşturulmuş. Üzerine yazılmadı.', 1;

    -- REPLACE kullanılmaz. Her mantıksal dosya yeni ve benzersiz fiziksel yola taşınır.
    SET @Sql = N'RESTORE DATABASE ' + QUOTENAME(@TargetDatabase)
        + N' FROM DISK = @Path WITH FILE = 1, RECOVERY, CHECKSUM, STATS = 10' + @Moves + N';';
    EXEC sys.sp_executesql @Sql, N'@Path nvarchar(4000)', @Path = @BackupFile;

    SELECT @SourceDatabase AS SourceDatabase, @TargetDatabase AS TargetDatabase,
        @BackupFile AS BackupFile, state_desc AS TargetState
    FROM sys.databases
    WHERE name = @TargetDatabase;

    SELECT LogicalName, [Type], TargetPath FROM @TargetFiles ORDER BY FileID;
END TRY
BEGIN CATCH
    -- Önceki aşama başarısızsa sonraki aşamalara geçme; özgün SQL hatasını döndür.
    -- Kaynağı, yedeği veya oluşmuş hedefi otomatik silme.
    THROW;
END CATCH;
GO
