using System.ComponentModel.DataAnnotations;

namespace Entities;

public class Department : BaseEntityCreated, IBaseEntityName
 
{

    // Özellikler
 
    [Required(ErrorMessage = "Bölüm adı zorunludur.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Bölüm adı 1-100 karakter olmalıdır.")]
    public string? Name { get; set; }

    // Gezinme Özellikleri
 
    public ICollection<Student> Students { get; set; } = [];

    public override string ToString() => $"{Id} - {Name}";
 
}
