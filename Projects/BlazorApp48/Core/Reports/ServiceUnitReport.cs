using System.Globalization;
using Entities;

namespace Reports;

public sealed class ServiceUnitReport(ReportRenderer renderer) : Report<ServiceUnit>(renderer)
{
    public override string Title => "Seçilen birimler";
    public override IReadOnlyList<ReportColumn<ServiceUnit>> Columns { get; } =
    [
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Birim", row => row.Name)
    ];
}
