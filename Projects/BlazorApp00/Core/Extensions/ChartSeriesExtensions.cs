using Charts;
using DbModels;

namespace Extensions;

public static class ChartSeriesExtensions
{
    // Hesaplama yordamda yapılır; burada satırlar serilere dönüştürülür.
    public static IReadOnlyList<ChartSeries> ToChartSeries(this IDbModel<ChartRow> model)
    {
        if (model.IsError) return [];
        var rows = model.Items.Select(item => item.Item).ToArray();
        var categories = rows.Select(row => row.Category).Distinct(StringComparer.Ordinal).ToArray();
        return rows.GroupBy(row => row.SeriesName, StringComparer.Ordinal)
            .Select(group =>
            {
                var values = group.ToDictionary(row => row.Category, row => row.Value, StringComparer.Ordinal);
                return new ChartSeries
                {
                    Name = group.Key,
                    Points = categories.Select(category => new ChartPoint(category, values.GetValueOrDefault(category))).ToArray()
                };
            }).ToArray();
    }

    public static string[] Categories(this IReadOnlyList<ChartSeries> series) =>
        series.SelectMany(item => item.Points).Select(point => point.Category)
            .Distinct(StringComparer.Ordinal).ToArray();

    public static double[] ValuesFor(this ChartSeries series, IReadOnlyList<string> categories)
    {
        var values = series.Points.ToDictionary(point => point.Category, point => point.Value, StringComparer.Ordinal);
        return categories.Select(category => values.GetValueOrDefault(category)).ToArray();
    }
}
