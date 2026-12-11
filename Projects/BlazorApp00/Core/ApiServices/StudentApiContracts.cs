using System.ComponentModel.DataAnnotations;

namespace ApiServices;

public class StudentApiInput
{
    [Required, StringLength(50)]
    public string? FirstName { get; set; }

    [StringLength(50)]
    public string? LastName { get; set; }
    [Range(0, 1)]
    public byte Gender { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? DepartmentId { get; set; }
}

public sealed class StudentApiRow : StudentApiInput
{
    public int Id { get; set; }
    public string? ImagePath { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedDateTime { get; set; }
}

public sealed record DepartmentApiRow(int Id, string? Name);
