using System.ComponentModel.DataAnnotations;

namespace ApiServices;

public class RequestApiInput
{
    [Required, StringLength(120)]
    public string? Title { get; set; }

    [Required, StringLength(2000)]
    public string? Description { get; set; }
    [Range(0, 3)]
    public byte Status { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? ServiceUnitId { get; set; }

    [StringLength(1024)]
    public string? ImagePath { get; set; }

    public bool ClearImagePath { get; set; }
}

public sealed class RequestApiRow : RequestApiInput
{
    public int Id { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedDateTime { get; set; }
}

public sealed record ServiceUnitApiRow(int Id, string? Name);
