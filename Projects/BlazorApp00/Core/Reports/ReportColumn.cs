namespace Reports;

// Width verilmezse sütun kalan alanı diğer göreli sütunlarla paylaşır.
public sealed record ReportColumn<T>(string Title, Func<T, string?> Value, float? Width = null, bool IsImage = false);
