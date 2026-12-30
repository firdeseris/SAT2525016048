namespace Charts;

public class ChartSeries
{
    public string Name { get; init; } = "";
    public bool LocalizeName { get; init; }
    public IReadOnlyList<ChartPoint> Points { get; init; } = [];
}
