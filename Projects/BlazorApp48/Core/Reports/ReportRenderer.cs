using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Reports;

public sealed class ReportRenderer(ReportImageReader images)
{
    public byte[] Pdf<T>(string title, IReadOnlyList<ReportColumn<T>> columns, IReadOnlyList<T> rows)
    {
        var placeholder = columns.Any(column => column.IsImage) ? images.ReadPlaceholder() : null;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(style => style.FontSize(10));
            page.Header().Text(title).SemiBold().FontSize(18);
            page.Content().PaddingVertical(15).Table(table =>
            {
                table.ColumnsDefinition(definition =>
                {
                    foreach (var column in columns)
                        if (column.Width is { } width)
                            definition.ConstantColumn(width);
                        else
                            definition.RelativeColumn();
                });
                table.Header(header =>
                {
                    foreach (var column in columns)
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(column.Title).SemiBold();
                });
                foreach (var row in rows)
                    foreach (var column in columns)
                    {
                        var cell = table.Cell().Element(CellStyle);
                        var value = column.Value(row);
                        if (!column.IsImage)
                        {
                            cell.Text(value ?? "");
                            continue;
                        }
                        var pictureCell = cell.Height(46);
                        var picture = images.ReadPicture(value);
                        if (picture is not null)
                            pictureCell.Image(picture).FitArea();
                        else if (placeholder is not null)
                            pictureCell.Svg(placeholder).FitArea();
                        else
                            pictureCell.AlignCenter().Text("Resim yok").FontSize(8);
                    }
            });
            page.Footer().AlignRight().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();
    }

    private static IContainer CellStyle(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignMiddle();

    public byte[] Csv<T>(IReadOnlyList<ReportColumn<T>> columns, IReadOnlyList<T> rows)
    {
        var exportColumns = columns.Where(column => !column.IsImage).ToArray();
        var text = new StringBuilder();
        text.Append(string.Join(',', exportColumns.Select(column => Quote(column.Title)))).Append("\r\n");
        foreach (var row in rows)
            text.Append(string.Join(',', exportColumns.Select(column => Quote(column.Value(row))))).Append("\r\n");
        return [..Encoding.UTF8.GetPreamble(), ..Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Quote(string? value)
    {
        value ??= "";
        // Hesap tablosunda formül olarak yorumlanabilecek metinleri etkisizleştir.
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '\t' or '\r')
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
