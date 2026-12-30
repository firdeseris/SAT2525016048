using ApiServices;
using Entities;

namespace FileStorage;

public sealed class RequestImageService(ApiService api)
    : EntityImageService<ServiceRequest>(api)
{
    protected override string Route => RequestApiDefinition.RoutePath;
    public override string? GetPath(ServiceRequest entity) => entity.ImagePath;
    public override void SetPath(ServiceRequest entity, string? path) => entity.ImagePath = path;
}
