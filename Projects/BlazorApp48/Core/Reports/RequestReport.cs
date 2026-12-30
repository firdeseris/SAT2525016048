using System.Globalization;

namespace Reports;

public sealed class RequestReport(ReportRenderer renderer) : Report<RequestReportRow>(renderer)
{
    public override string Title => "Seçilen talepler";
    public override IReadOnlyList<ReportColumn<RequestReportRow>> Columns { get; } =
    [
        new("Ek görsel", row => row.ImagePath, 56, IsImage: true),
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Başlık", row => row.Title),
        new("Açıklama", row => row.Description),
        new("Birim", row => row.ServiceUnitName)
    ];
}
