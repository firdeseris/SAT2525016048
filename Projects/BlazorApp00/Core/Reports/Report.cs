namespace Reports;

// Tabloya özel rapor yalnızca başlığı ve sütun eşleştirmelerini tanımlar.
public abstract class Report<T>(ReportRenderer renderer)
{
    public abstract string Title { get; }
    public abstract IReadOnlyList<ReportColumn<T>> Columns { get; }
    public byte[] Pdf(IReadOnlyList<T> rows) => renderer.Pdf(Title, Columns, rows);
    public byte[] Csv(IReadOnlyList<T> rows) => renderer.Csv(Columns, rows);
}
