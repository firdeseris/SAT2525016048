using System.Globalization;

namespace Reports;

public sealed class StudentReport(ReportRenderer renderer) : Report<StudentReportRow>(renderer)
{
    public override string Title => "Seçilen öğrenciler";
    public override IReadOnlyList<ReportColumn<StudentReportRow>> Columns { get; } =
    [
        new("Resim", row => row.ImagePath, 56, IsImage: true),
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Ad", row => row.FirstName),
        new("Soyad", row => row.LastName),
        new("Bölüm", row => row.DepartmentName)
    ];
}
