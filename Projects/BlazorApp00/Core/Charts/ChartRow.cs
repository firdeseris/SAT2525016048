using System.ComponentModel.DataAnnotations;

namespace Charts;

// Grafik yordamlarının ortak çıktı sözleşmesi.
public sealed class ChartRow
{
    [Display(Name = "Kategori")]
    public string Category { get; set; } = "";

    [Display(Name = "Seri")]
    public string SeriesName { get; set; } = "";

    [Display(Name = "Değer")]
    public double Value { get; set; }
}
