USE BlazorApp00
GO

CREATE OR ALTER PROCEDURE School.Sp_Get_Students_Count_Chart
    @Pagination nvarchar(max), @Where nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    -- Varsayılan: kategori=bölüm, seri=cinsiyet. SeriesBy=Department ile eksenler yer değiştirir.
    DECLARE @SeriesBy nvarchar(20) = COALESCE(JSON_VALUE(@Where, '$.SeriesBy'), N'Gender');

    ;WITH departments AS
    (
        SELECT Id,
            CASE WHEN COUNT(*) OVER(PARTITION BY Name) > 1
                THEN CONCAT(COALESCE(Name, N'Bölüm'), N' (', Id, N')')
                ELSE COALESCE(NULLIF(Name, N''), CONCAT(N'Bölüm ', Id)) END AS Category
        FROM School.Department
    ), genders AS
    (
        SELECT * FROM (VALUES (0, N'Erkek'), (1, N'Kız')) value(Gender, Name)
    ), counts AS
    (
        SELECT d.Id, d.Category, g.Gender, g.Name, CONVERT(float, COUNT(s.Id)) AS Value
        FROM departments d
        CROSS JOIN genders g
        LEFT JOIN School.Student s ON s.DepartmentId = d.Id AND s.Gender = g.Gender
        GROUP BY d.Id, d.Category, g.Gender, g.Name
    )
    SELECT
        CASE WHEN @SeriesBy = N'Department' THEN Category ELSE Name END AS SeriesName,
        CASE WHEN @SeriesBy = N'Department' THEN Name ELSE Category END AS Category,
        Value,
        COUNT(*) OVER() AS TotalRecordCount,
        1 AS TotalPageCount
    FROM counts
    ORDER BY
        CASE WHEN @SeriesBy = N'Department' THEN Id ELSE Gender END,
        CASE WHEN @SeriesBy = N'Department' THEN Gender ELSE Id END;
END;
GO
