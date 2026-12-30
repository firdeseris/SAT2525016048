using System.ComponentModel.DataAnnotations;
using Enums;

namespace ApiServices;

public sealed record ApiResult(string Message);

public sealed record ImagePathSaveRequest(string? ImagePath);

public sealed record ImagePathSaveResult(bool Saved, string Message, string? PreviousImagePath);

public sealed class ApiQuery
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;
    [Range(1, 1000)]
    public int PageSize { get; set; } = 10;
    [Required, StringLength(100)]
    public string OrderBy { get; set; } = "Id ASC";
    [Required]
    public Dictionary<string, string> Where { get; set; } = [];
}

public sealed class ApiPage<T>
{
    public T[] Items { get; set; } = [];
    public int PageNumber { get; set; }
    public int TotalRecordCount { get; set; }
    public int TotalPageCount { get; set; }
}

public sealed class ApiChange<TInput> : IValidatableObject where TInput : class
{
    public int Id { get; set; }
    [EnumDataType(typeof(Operation))]
    public Operation Operation { get; set; }
    public TInput? Value { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Operation != Operation.Insert && Id <= 0)
            yield return new ValidationResult("Geçerli kayıt kimliği gerekir.", [nameof(Id)]);
        if (Operation == Operation.Insert && Id != 0)
            yield return new ValidationResult("Yeni kayıtta Id sıfır olmalıdır.", [nameof(Id)]);
        if (Operation != Operation.Delete && Value is null)
            yield return new ValidationResult("Kayıt bilgileri gerekir.", [nameof(Value)]);
    }
}
