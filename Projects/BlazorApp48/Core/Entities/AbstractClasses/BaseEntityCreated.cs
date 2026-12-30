using System.ComponentModel.DataAnnotations;

namespace Entities;

public abstract class BaseEntityCreated : IBaseEntity, IBaseEntityCreated
 
{

    // Özellikler
 
    public int Id { get; set; }

    [Display(Name = "CreatedBy")]
    public string? CreatedBy { get; set; } = "aaa";

    [Display(Name = "CreatedDateTime")]
    public DateTime CreatedDateTime { get; set; } = DateTime.Now;
 
}
