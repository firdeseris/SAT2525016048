using Extensions;

namespace Charts;

public sealed class ScottPlotChartService
{
    public string Render(IReadOnlyList<ChartSeries> series, ChartType type, string title = "")
    {
        if (type == ChartType.Pie && series.Count != 1)
            throw new ArgumentException("Bir pasta grafiğine tek seri gönderilmelidir.", nameof(series));

        using var plot = new ScottPlot.Plot();
        var categories = series.Categories();
        var positions = Enumerable.Range(0, categories.Length).Select(index => (double)index).ToArray();
        var palette = new ScottPlot.Palettes.Category10();

        if (type == ChartType.Pie)
        {
            var slices = series[0].Points.Select((point, index) => new ScottPlot.PieSlice
            {
                Value = Math.Max(0, point.Value),
                Label = $"{point.Category}: {point.Value:G}",
                FillColor = palette.GetColor(index)
            }).Where(slice => slice.Value > 0).ToArray();
            if (slices.Length == 0)
                plot.Title("Gösterilecek pozitif değer yok.");
            else
                plot.Add.Pie(slices).SliceLabelDistance = 1.15;
            plot.Axes.Frameless();
            plot.HideGrid();
        }
        else
        {
            var barWidth = 0.8 / Math.Max(1, series.Count);
            for (var index = 0; index < series.Count; index++)
            {
                var item = series[index];
                var values = item.ValuesFor(categories);
                var color = palette.GetColor(index);
                if (type == ChartType.Bar)
                {
                    var offset = (index - (series.Count - 1) / 2.0) * barWidth;
                    var bars = values.Select((value, category) => new ScottPlot.Bar
                    {
                        Position = positions[category] + offset,
                        Value = value,
                        Size = barWidth * 0.9,
                        FillColor = color
                    }).ToArray();
                    plot.Add.Bars(bars);
                    plot.Legend.ManualItems.Add(new() { LabelText = item.Name, FillColor = color });
                }
                else
                {
                    var line = plot.Add.Scatter(positions, values);
                    line.LegendText = item.Name;
                    line.Color = color;
                    line.LineWidth = 2;
                    line.MarkerSize = 7;
                }
            }
            plot.ShowLegend();
            plot.Axes.Bottom.SetTicks(positions, categories);
            plot.Axes.Bottom.TickLabelStyle.Rotation = -25;
            plot.Axes.Bottom.TickLabelStyle.Alignment = ScottPlot.Alignment.MiddleRight;
            plot.Axes.Bottom.MinimumSize = 90;
            var allValues = series.SelectMany(item => item.Points).Select(point => point.Value).ToArray();
            plot.Axes.SetLimitsY(Math.Min(0, allValues.DefaultIfEmpty().Min() * 1.1),
                Math.Max(1, allValues.DefaultIfEmpty().Max() * 1.15));
            plot.Axes.SetLimitsX(-0.6, Math.Max(0.6, categories.Length - 0.4));
        }

        if (type != ChartType.Pie || series[0].Points.Any(point => point.Value > 0))
            plot.Title(title);
        return "data:image/png;base64," + Convert.ToBase64String(plot.GetImageBytes(960, 480, ScottPlot.ImageFormat.Png));
    }
}
