using Entities;

namespace ApiServices;

public sealed class RequestApiDefinition : EntityApiDefinition<ServiceRequest, RequestApiInput, RequestApiRow>
{
    public const string RoutePath = "api/requests";
    public override string Route => RoutePath;
    public override string GetProcedure => "Municipality.Sp_Get_Requests";
    public override string SetProcedure => "Municipality.Sp_Set_Requests";
    public override string SearchField => nameof(ServiceRequest.Title);
    public override IReadOnlyList<string> Fields { get; } =
    [nameof(ServiceRequest.Id), nameof(ServiceRequest.Title), nameof(ServiceRequest.Description), nameof(ServiceRequest.Status), nameof(ServiceRequest.ServiceUnitId)];

    public override RequestApiInput Input(ServiceRequest entity) => new()
    {
        Title = entity.Title,
        Description = entity.Description,
        Status = entity.Status,
        ServiceUnitId = entity.ServiceUnitId,
        ImagePath = entity.ImagePath,
        ClearImagePath = entity.ImagePath is null
    };

    public override ServiceRequest Entity(RequestApiInput input) => new()
    {
        Title = input.Title,
        Description = input.Description,
        Status = input.Status,
        ServiceUnitId = input.ServiceUnitId,
        // Omitted paths leave an existing image unchanged; explicit clears remain supported.
        ImagePath = input.ClearImagePath ? null : input.ImagePath ?? ""
    };

    public override ServiceRequest EntityFromRow(RequestApiRow row) => new()
    {
        Id = row.Id,
        Title = row.Title,
        Description = row.Description,
        Status = row.Status,
        ServiceUnitId = row.ServiceUnitId,
        ImagePath = row.ImagePath,
        CreatedBy = row.CreatedBy,
        CreatedDateTime = row.CreatedDateTime
    };

    public override RequestApiRow Row(ServiceRequest entity) => new()
    {
        Id = entity.Id,
        Title = entity.Title,
        Description = entity.Description,
        Status = entity.Status,
        ServiceUnitId = entity.ServiceUnitId,
        ImagePath = entity.ImagePath,
        CreatedBy = entity.CreatedBy,
        CreatedDateTime = entity.CreatedDateTime
    };
}
