namespace EFClasses;

// EF alt bileşenlerinin paylaştığı liste, sorgu ölçütleri ve işlem durumu.
public sealed class EFModel<T>
{
    public IReadOnlyList<EFColumn<T>> Columns { get; init; } = [];
    public T[] Items { get; set; } = [];
    public string FilterProperty { get; set; } = "";
    public string FilterValue { get; set; } = "";
    public string SortProperty { get; set; } = "Id";
    public bool Descending { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
    public bool IsBusy { get; set; }
    public string? Message { get; set; }
}
