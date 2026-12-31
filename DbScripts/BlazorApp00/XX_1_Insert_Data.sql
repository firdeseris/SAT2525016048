USE [BlazorApp00];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Önce öğrencileri, ardından bölümleri sil; identity sayaçlarını sıfırla.
    DELETE FROM School.Student;
    DELETE FROM School.Department;

    DBCC CHECKIDENT ('School.Student', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('School.Department', RESEED, 0) WITH NO_INFOMSGS;

    -- Mevcut proje şemasında doğum tarihi alanı yoktur.
    -- Alan henüz eklenmemişse bu betik oluşturur; uygulama modelini değiştirmez.
    IF COL_LENGTH(N'School.Student', N'BirthDate') IS NULL
    BEGIN
        ALTER TABLE School.Student ADD BirthDate date NULL;
    END;

    DECLARE @CreatedDateTime datetime2 = SYSDATETIME();

    -- Veri havuzları Türk alfabesine göre sıralıdır; adları virgülle ayırarak düzenleyebilirsiniz.
    DECLARE @bolum_adlar nvarchar(max) = N'Aşçılık,Bankacılık ve Sigortacılık,Bilgisayar Programcılığı,Bilgisayar Teknolojisi,Büro Yönetimi ve Yönetici Asistanlığı,Çocuk Gelişimi,Dış Ticaret,Elektrik,Elektronik Teknolojisi,Grafik Tasarımı,Harita ve Kadastro,İlk ve Acil Yardım,İnşaat Teknolojisi,İşletme Yönetimi,Lojistik,Makine,Mekatronik,Mimari Restorasyon,Muhasebe ve Vergi Uygulamaları,Otomotiv Teknolojisi,Tıbbi Dokümantasyon ve Sekreterlik,Turizm ve Otel İşletmeciliği,Web Tasarımı ve Kodlama';

    DECLARE @erkek_adlar nvarchar(max) = N'Abdullah,Ahmet,Ali,Alperen,Arda,Baran,Barış,Batuhan,Berat,Berkay,Burak,Efe,Emir,Emirhan,Emre,Enes,Eren,Fatih,Ferhat,Furkan,Halil,Hamza,Hasan,Hüseyin,İbrahim,İsmail,Kaan,Kadir,Kerem,Mehmet,Mehmet Ali,Mert,Muhammed,Muhammet,Murat,Mustafa,Oğuzhan,Onur,Osman,Ömer,Ömer Faruk,Ramazan,Samet,Serhat,Serkan,Umut,Yasin,Yiğit,Yunus Emre,Yusuf';

    DECLARE @kadin_adlar nvarchar(max) = N'Aleyna,Ayşe,Ayşegül,Ayşenur,Azra,Berfin,Betül,Beyza,Buse,Büşra,Ceren,Damla,Dilan,Dilara,Ecrin,Edanur,Elif,Emine,Esma,Esmanur,Esra,Eylül,Fatma,Gamze,Gizem,Hatice,Hilal,İlayda,İrem,Kübra,Medine,Melek,Melike,Melisa,Merve,Meryem,Nehir,Nisa,Nisanur,Rabia,Semanur,Sıla,Sude,Sudenaz,Sümeyye,Şevval,Yağmur,Yaren,Zehra,Zeynep';

    DECLARE @soyadlar nvarchar(max) = N'Acar,Akın,Aksoy,Aksu,Aktaş,Alkan,Altun,Arslan,Aslan,Ateş,Avcı,Ay,Aydemir,Aydın,Bayram,Bozkurt,Bulut,Can,Ceylan,Coşkun,Çakır,Çakmak,Çalışkan,Çelik,Çetin,Çetinkaya,Çınar,Çiçek,Çiftçi,Çoban,Çolak,Demir,Demirci,Demirel,Deniz,Doğan,Dönmez,Duman,Erdem,Erdoğan,Eren,Erol,Genç,Gök,Gül,Güler,Gümüş,Gündüz,Güneş,Güngör,Güven,Işık,Kahraman,Kaplan,Kara,Karaca,Karakaya,Karaman,Karataş,Kartal,Kaya,Keskin,Kılıç,Kılınç,Koç,Koçak,Korkmaz,Köse,Kurt,Küçük,Mutlu,Öz,Özcan,Özdemir,Özer,Özkan,Öztürk,Polat,Sarı,Sönmez,Şahin,Şen,Şimşek,Taş,Tekin,Tunç,Turan,Uçar,Uysal,Uzun,Ünal,Yalçın,Yaman,Yaşar,Yavuz,Yıldırım,Yıldız,Yılmaz,Yiğit,Yüksel';

    -- Her program için 20-50 arasında, farklı sayıda öğrenci üretilecek.
    DECLARE @Programs TABLE
    (
        ProgramNo int PRIMARY KEY,
        Name nvarchar(100) NOT NULL UNIQUE
    );

    -- STRING_SPLIT sıralı sonuç garanti etmez; numaraları ada göre oluştur.
    INSERT INTO @Programs (ProgramNo, Name)
    SELECT ROW_NUMBER() OVER (ORDER BY TRIM(value)), TRIM(value)
    FROM STRING_SPLIT(@bolum_adlar, N',')
    WHERE TRIM(value) <> N'';

    INSERT INTO School.Department (Name, CreatedDateTime)
    SELECT Name, @CreatedDateTime
    FROM @Programs;

    -- Gender: 0 = Erkek, 1 = Kadın (uygulamadaki Gender enum değerleri).
    DECLARE @FirstNames TABLE
    (
        NameNo int NOT NULL,
        Gender tinyint NOT NULL,
        FirstName nvarchar(50) NOT NULL,
        PRIMARY KEY (NameNo, Gender)
    );

    -- NVİ: 2001-2010 yıllarında doğanlara en çok verilen 50 kadın ve erkek adı.
    -- https://nvi.gov.tr/kurumlar/nvi.gov.tr/Genel_Mudurluk/istatistikler/2001_2010Tarihleri_Arasinda_En_cok_Verilen_isimler.pdf
    INSERT INTO @FirstNames (NameNo, Gender, FirstName)
    SELECT ROW_NUMBER() OVER (ORDER BY TRIM(value)), 0, TRIM(value)
    FROM STRING_SPLIT(@erkek_adlar, N',')
    WHERE TRIM(value) <> N''
    UNION ALL
    SELECT ROW_NUMBER() OVER (ORDER BY TRIM(value)), 1, TRIM(value)
    FROM STRING_SPLIT(@kadin_adlar, N',')
    WHERE TRIM(value) <> N'';

    DECLARE @LastNames TABLE
    (
        NameNo int PRIMARY KEY,
        LastName nvarchar(50) NOT NULL
    );

    -- Türkiye’de yaygın kullanılan 100 soyadı (Forebears listesi; Türkçe yazımlarla).
    -- https://forebears.io/turkey/surnames
    INSERT INTO @LastNames (NameNo, LastName)
    SELECT ROW_NUMBER() OVER (ORDER BY TRIM(value)), TRIM(value)
    FROM STRING_SPLIT(@soyadlar, N',')
    WHERE TRIM(value) <> N'';

    DROP TABLE IF EXISTS #StudentSeed;

    CREATE TABLE #StudentSeed
    (
        FirstName nvarchar(50) NOT NULL,
        LastName nvarchar(50) NOT NULL,
        Gender tinyint NOT NULL,
        DepartmentId int NOT NULL,
        BirthDate date NOT NULL,
        CreatedDateTime datetime2 NOT NULL
    );

    ;WITH Numbers AS
    (
        SELECT Tens.Value * 10 + Ones.Value + 1 AS StudentNo
        FROM (VALUES (0), (1), (2), (3), (4)) AS Tens(Value)
        CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS Ones(Value)
    ),
    Students AS
    (
        SELECT
            Department.Id AS DepartmentId,
            (Program.ProgramNo - 1) * 50 + Numbers.StudentNo AS SeedNo,
            ROW_NUMBER() OVER (ORDER BY Program.ProgramNo, Numbers.StudentNo) - 1 AS NameSeed
        FROM @Programs AS Program
        INNER JOIN School.Department AS Department ON Department.Name = Program.Name
        CROSS JOIN Numbers
        WHERE Numbers.StudentNo <= 20 + (Program.ProgramNo * 7 % 31)
    )
    INSERT INTO #StudentSeed (FirstName, LastName, Gender, DepartmentId, BirthDate, CreatedDateTime)
    SELECT
        FirstNames.FirstName,
        LastNames.LastName,
        FirstNames.Gender,
        Students.DepartmentId,
        -- 2000-01-01 dahil, 2009-01-01 hariç: artık yıllar da kapsanır.
        DATEADD(DAY, (Students.SeedNo * 137) % DATEDIFF(DAY, '20000101', '20090101'),
            CONVERT(date, '20000101')),
        @CreatedDateTime
    FROM Students
    INNER JOIN @FirstNames AS FirstNames
        ON FirstNames.NameNo = (Students.NameSeed / 2) % 50 + 1
        AND FirstNames.Gender = Students.NameSeed % 2
    -- Soyadlarını satırlar arasında dağıt; her 100 kayıtta eşleşmeyi kaydır.
    -- Böylece aynı bölümde tek soyadı tekrarlanmaz, farklı ad-soyad çiftleri oluşur.
    INNER JOIN @LastNames AS LastNames
        ON LastNames.NameNo = (Students.NameSeed * 37 + 2 * (Students.NameSeed / 100)) % 100 + 1;

    -- BirthDate aynı çalıştırmada eklenmiş olabilir; bu ifadeyi sonradan derle.
    EXEC sys.sp_executesql N'
        INSERT INTO School.Student
            (FirstName, LastName, Gender, DepartmentId, BirthDate, CreatedDateTime)
        SELECT FirstName, LastName, Gender, DepartmentId, BirthDate, CreatedDateTime
        FROM #StudentSeed;

        IF EXISTS
        (
            SELECT 1 FROM School.Student
            WHERE BirthDate IS NULL OR BirthDate < ''20000101'' OR BirthDate >= ''20090101''
        )
        BEGIN
            THROW 50001, N''Öğrencilerin doğum tarihleri 2000-2008 aralığında olmalıdır.'', 1;
        END;
    ';

    IF (SELECT COUNT(*) FROM School.Department) <> 23
        OR (SELECT COUNT(*) FROM School.Student) <> 811
        OR EXISTS
        (
            SELECT Department.Id
            FROM School.Department AS Department
            LEFT JOIN School.Student AS Student ON Student.DepartmentId = Department.Id
            GROUP BY Department.Id
            HAVING COUNT(Student.Id) NOT BETWEEN 20 AND 50
        )
    BEGIN
        THROW 50002, N'23 bölüm, toplam 811 öğrenci ve bölüm başına 20-50 öğrenci bekleniyor.', 1;
    END;

    DROP TABLE #StudentSeed;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

-- Sonuç: 23 önlisans programı, toplam 811 öğrenci.
SELECT
    Department.Id,
    Department.Name AS DepartmentName,
    COUNT(Student.Id) AS StudentCount
FROM School.Department AS Department
LEFT JOIN School.Student AS Student ON Student.DepartmentId = Department.Id
GROUP BY Department.Id, Department.Name
ORDER BY Department.Id;

EXEC sys.sp_executesql N'
    SELECT
        COUNT(*) AS TotalStudents,
        MIN(BirthDate) AS MinBirthDate,
        MAX(BirthDate) AS MaxBirthDate
    FROM School.Student;
';
