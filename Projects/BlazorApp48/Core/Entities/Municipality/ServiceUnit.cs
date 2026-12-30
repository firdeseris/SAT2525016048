using System.ComponentModel.DataAnnotations;
using Attributes;

namespace Entities;

public class ServiceUnit : BaseEntityCreated, IBaseEntityName
 
{

    // Özellikler
 
    [LocalizedRequired("ServiceUnitNameRequired")]
    [LocalizedStringLength(100, 1, "ServiceUnitNameLength")]
    public string? Name { get; set; }

    // Gezinme Özellikleri
 
    public ICollection<ServiceRequest> Requests { get; set; } = [];

    public override string ToString() => $"{Id} - {Name}";
 
}
