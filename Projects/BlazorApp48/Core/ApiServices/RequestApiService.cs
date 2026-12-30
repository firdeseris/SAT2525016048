using Authorization;
using Entities;
using Microsoft.Extensions.Localization;
using Resources;

namespace ApiServices;

public sealed class RequestApiService(
    ApiService api,
    OperationAuthorization authorization,
    RequestApiDefinition definition,
    IStringLocalizer<ResourceX> localizer)
    : EntityApiService<ServiceRequest, RequestApiInput, RequestApiRow>(api, authorization, definition, localizer)
{
    // Talep formuna özel birim seçenekleri.
    public async Task<ServiceUnitApiRow[]> GetServiceUnitsAsync()
    {
        await Authorization.RequireAdministratorAsync();
        return await Api.GetAsync<ServiceUnitApiRow[]>(definition.Route + "/units");
    }
}
