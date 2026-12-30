using System.ComponentModel.DataAnnotations;

namespace Charts;

// Grafik yordamlarının ortak çıktı sözleşmesi.
public sealed class ChartRow
{
    [Display(Name = "Category")]
    public string Category { get; set; } = "";

    [Display(Name = "Series")]
    public string SeriesName { get; set; } = "";

    [Display(Name = "Value")]
    public double Value { get; set; }
}
