using System.Globalization;
using Entities;

namespace Reports;

public sealed class DepartmentReport(ReportRenderer renderer) : Report<Department>(renderer)
{
    public override string Title => "Seçilen bölümler";
    public override IReadOnlyList<ReportColumn<Department>> Columns { get; } =
    [
        new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture), 35),
        new("Bölüm", row => row.Name)
    ];
}
