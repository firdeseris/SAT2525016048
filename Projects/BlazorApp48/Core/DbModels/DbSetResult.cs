namespace DbModels;

public sealed class DbSetResult
{
    public int OperationType { get; set; }
    // Başarıda etkilenen satır sayısı (>= 0), hatada negatif SQL hata kodu.
    public int AffectedCount { get; set; }
    public string? Message { get; set; }
}
