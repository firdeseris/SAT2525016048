using ApiServices;
using DbContexts;
using DbProviders;
using Entities;
using IdentityManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Resources;

namespace Controllers;

[Authorize]
[ApiController, Route(RequestApiDefinition.RoutePath)]
public sealed class RequestsController(
    IDbProvider<ServiceRequest> provider,
    IDbProvider<ServiceUnit> units,
    RequestApiDefinition definition,
    UserAccessService access,
    RequestImagePathReader imagePathReader,
    IDbContextFactory<XDbContext> contextFactory,
    IStringLocalizer<ResourceX> localizer,
    ILogger<EntityApiController<ServiceRequest, RequestApiInput, RequestApiRow>> logger)
    : EntityApiController<ServiceRequest, RequestApiInput, RequestApiRow>(provider, definition, access, logger, localizer)
{
    protected override Task EnrichAsync(IReadOnlyCollection<ServiceRequest> entities) =>
        imagePathReader.EnrichAsync(entities);

    [HttpPost("{id:int:min(1)}/image")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<ActionResult<ImagePathSaveResult>> SaveImage(int id, ImagePathSaveRequest request)
    {
        if (request.ImagePath is not null
            && (!request.ImagePath.StartsWith("/uploads/images/", StringComparison.Ordinal)
                || !request.ImagePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || request.ImagePath.Contains("..", StringComparison.Ordinal)))
            return BadRequest(new ApiResult(Localizer["InvalidRequestImagePath"].Value));

        await using var db = await contextFactory.CreateDbContextAsync();
        var current = await db.Requests
            .Where(item => item.Id == id)
            .Select(item => new { item.ImagePath })
            .SingleOrDefaultAsync();
        if (current is null)
            return NotFound(new ApiResult(Localizer["RequestNotFound"].Value));

        var affected = await db.Requests
            .Where(item => item.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ImagePath, request.ImagePath));
        if (affected != 1)
            return NotFound(new ApiResult(Localizer["RequestNotFound"].Value));

        return Ok(new ImagePathSaveResult(true, Localizer["ImageSaved"].Value, current.ImagePath));
    }

    [HttpGet("units")]
    public async Task<ActionResult<ServiceUnitApiRow[]>> ServiceUnits()
    {
        try
        {
            var rows = await DbReader.ReadAllAsync(units, "Municipality.Sp_Get_ServiceUnits");
            return Ok(rows.Select(row => new ServiceUnitApiRow(row.Id, row.Name)).ToArray());
        }
        catch (InvalidOperationException)
        {
            return Problem(Localizer["ServiceUnitsLoadError"].Value);
        }
    }
}
