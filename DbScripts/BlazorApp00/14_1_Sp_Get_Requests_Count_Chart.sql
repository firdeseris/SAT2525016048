USE BlazorApp48
GO

CREATE OR ALTER PROCEDURE Municipality.Sp_Get_Requests_Count_Chart
    @Pagination nvarchar(max), @Where nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;

    -- ScottPlot ve diğer grafikler için tek-serili özet modları.
    DECLARE @ChartMode nvarchar(20) = COALESCE(JSON_VALUE(@Where, '$.ChartMode'), N'StatusByUnit');

    IF @ChartMode = N'Unit'
    BEGIN
        ;WITH units AS
        (
            SELECT Id,
                CASE WHEN COUNT(*) OVER(PARTITION BY Name) > 1
                    THEN CONCAT(COALESCE(Name, N'Birim'), N' (', Id, N')')
                    ELSE COALESCE(NULLIF(Name, N''), CONCAT(N'Birim ', Id)) END AS Category
            FROM Municipality.ServiceUnit
        )
        SELECT N'Talep sayısı' AS SeriesName,
               unit.Category AS Category,
               CONVERT(float, COUNT(request.Id)) AS Value,
               COUNT(*) OVER() AS TotalRecordCount,
               1 AS TotalPageCount
        FROM units unit
        LEFT JOIN Municipality.ServiceRequest request ON request.ServiceUnitId = unit.Id
        GROUP BY unit.Id, unit.Category
        ORDER BY COUNT(request.Id) DESC, unit.Id;
        RETURN;
    END;

    IF @ChartMode = N'Status'
    BEGIN
        ;WITH statuses AS
        (
            SELECT * FROM (VALUES
                (0, N'Alındı'),
                (1, N'İnceleniyor'),
                (2, N'Çözüldü'),
                (3, N'Reddedildi')
            ) value(Status, Name)
        )
        SELECT N'Talep sayısı' AS SeriesName,
               status.Name AS Category,
               CONVERT(float, COUNT(request.Id)) AS Value,
               COUNT(*) OVER() AS TotalRecordCount,
               1 AS TotalPageCount
        FROM statuses status
        LEFT JOIN Municipality.ServiceRequest request ON request.Status = status.Status
        GROUP BY status.Status, status.Name
        ORDER BY status.Status;
        RETURN;
    END;

    IF @ChartMode = N'Month'
    BEGIN
        ;WITH MonthOffsets AS
        (
            SELECT MonthOffset
            FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11)) monthValues(MonthOffset)
        ), months AS
        (
            SELECT DATEADD(month, MonthOffset,
                DATEADD(month, -11, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))) AS MonthStart
            FROM MonthOffsets
        ), counts AS
        (
            SELECT m.MonthStart, COUNT(request.Id) AS RequestCount
            FROM months m
            LEFT JOIN Municipality.ServiceRequest request
                ON request.CreatedDateTime >= m.MonthStart
                AND request.CreatedDateTime < DATEADD(month, 1, m.MonthStart)
            GROUP BY m.MonthStart
        )
        SELECT N'Talep sayısı' AS SeriesName,
               FORMAT(MonthStart, N'MMMM yyyy', N'tr-TR') AS Category,
               CONVERT(float, RequestCount) AS Value,
               COUNT(*) OVER() AS TotalRecordCount,
               1 AS TotalPageCount
        FROM counts
        ORDER BY MonthStart;
        RETURN;
    END;

    -- Varsayılan: kategori=birim, seri=durum. SeriesBy=ServiceUnit ile eksenler yer değiştirir.
    DECLARE @SeriesBy nvarchar(20) = COALESCE(JSON_VALUE(@Where, '$.SeriesBy'), N'Status');

    ;WITH units AS
    (
        SELECT Id,
            CASE WHEN COUNT(*) OVER(PARTITION BY Name) > 1
                THEN CONCAT(COALESCE(Name, N'Birim'), N' (', Id, N')')
                ELSE COALESCE(NULLIF(Name, N''), CONCAT(N'Birim ', Id)) END AS Category
        FROM Municipality.ServiceUnit
    ), statuses AS
    (
        SELECT * FROM (VALUES
            (0, N'Alındı'),
            (1, N'İnceleniyor'),
            (2, N'Çözüldü'),
            (3, N'Reddedildi')
        ) value(Status, Name)
    ), counts AS
    (
        SELECT unit.Id, unit.Category, status.Status, status.Name,
               CONVERT(float, COUNT(request.Id)) AS Value
        FROM units unit
        CROSS JOIN statuses status
        LEFT JOIN Municipality.ServiceRequest request
            ON request.ServiceUnitId = unit.Id AND request.Status = status.Status
        GROUP BY unit.Id, unit.Category, status.Status, status.Name
    )
    SELECT
        CASE WHEN @SeriesBy = N'ServiceUnit' THEN Category ELSE Name END AS SeriesName,
        CASE WHEN @SeriesBy = N'ServiceUnit' THEN Name ELSE Category END AS Category,
        Value,
        COUNT(*) OVER() AS TotalRecordCount,
        1 AS TotalPageCount
    FROM counts
    ORDER BY
        CASE WHEN @SeriesBy = N'ServiceUnit' THEN Id ELSE Status END,
        CASE WHEN @SeriesBy = N'ServiceUnit' THEN Status ELSE Id END;
END;
GO
