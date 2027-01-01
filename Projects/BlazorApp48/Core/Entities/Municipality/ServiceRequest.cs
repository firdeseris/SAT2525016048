using System.ComponentModel.DataAnnotations;
using Attributes;
using Enums;

namespace Entities;

public class ServiceRequest : BaseEntityCreated, IBaseEntityTitleDescription

{

    public ServiceRequest()
    {
        CreatedDateTime = DateTime.UtcNow;
    }

    // Özellikler

    [LocalizedRequired("RequestTitleRequired")]
    [LocalizedStringLength(120, 1, "RequestTitleLength")]
    public string? Title { get; set; }

    [LocalizedRequired("RequestDescriptionRequired")]
    [LocalizedStringLength(2000, 1, "RequestDescriptionLength")]
    public string? Description { get; set; }

    public byte Status { get; set; }

    [LocalizedRequired("ServiceUnitRequired")]
    public int? ServiceUnitId { get; set; }

    [Display(Name = "ImagePath")]
    [DataType(DataType.ImageUrl)]
    public string? ImagePath { get; set; }

    // Gezinme Özellikleri

    public ServiceUnit? ServiceUnit { get; set; }

}
