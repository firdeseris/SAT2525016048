namespace Charts;

public class ChartSeries
{
    public string Name { get; init; } = "";
    public IReadOnlyList<ChartPoint> Points { get; init; } = [];
}
