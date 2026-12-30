using System.ComponentModel.DataAnnotations;
using ApiServices;
using DbModels;
using DbProviders;
using Entities;
using Enums;
using IdentityManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Resources;

namespace Controllers;

// Somut controller yalnızca Route ve tablo tanımını seçer; eylemler miras alınır.
public abstract class EntityApiController<TEntity, TInput, TRow>(
    IDbProvider<TEntity> provider,
    EntityApiDefinition<TEntity, TInput, TRow> definition,
    UserAccessService access,
    ILogger<EntityApiController<TEntity, TInput, TRow>> logger,
    IStringLocalizer<ResourceX> localizer) : ControllerBase
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    protected IStringLocalizer<ResourceX> Localizer => localizer;

    protected IDbProvider<TEntity> Provider => provider;

    protected virtual Task EnrichAsync(IReadOnlyCollection<TEntity> entities) => Task.CompletedTask;

    [HttpGet]
    public async Task<ActionResult<TRow[]>> List([FromQuery] string? search)
    {
        var model = definition.CreateModel();
        model.Pagination.PageSize = 100;
        model.Where[definition.SearchField] = search ?? "";
        await provider.GetItemsAsync(model);
        if (!model.IsError)
            await EnrichAsync(model.Items.Select(row => row.Item).ToArray());
        return model.IsError ? Problem(Localizer["RecordsLoadError"].Value) : Ok(model.Items.Select(row => definition.Row(row.Item)).ToArray());
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<TRow>> One(int id)
    {
        var model = definition.CreateModel();
        model.Where["Id"] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await provider.GetItemsAsync(model);
        if (model.IsError)
            return Problem(Localizer["RecordOpenError"].Value);
        var row = model.Items.FirstOrDefault();
        if (row is not null)
            await EnrichAsync(new[] { row.Item });
        return row is null ? NotFound() : Ok(definition.Row(row.Item));
    }

    [HttpPost("query")]
    public async Task<ActionResult<ApiPage<TRow>>> Query(ApiQuery query)
    {
        var order = query.OrderBy.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (order.Length != 2 || !definition.Fields.Contains(order[0]) || order[1] is not ("ASC" or "DESC")
            || query.Where.Any(filter => !definition.Fields.Contains(filter.Key) || filter.Value is null || filter.Value.Length > 4000))
            return BadRequest(new ApiResult(Localizer["InvalidFilterOrSort"].Value));

        var model = definition.CreateModel();
        model.Pagination.PageNumber = query.PageNumber;
        model.Pagination.PageSize = query.PageSize;
        model.Pagination.OrderBy = string.Join(' ', order);
        foreach (var filter in query.Where)
            model.Where[filter.Key] = filter.Value;
        await provider.GetItemsAsync(model);
        if (model.IsError)
            return Problem(Localizer["RecordsLoadError"].Value);
        await EnrichAsync(model.Items.Select(row => row.Item).ToArray());
        return Ok(new ApiPage<TRow>
        {
            Items = model.Items.Select(row => definition.Row(row.Item)).ToArray(),
            PageNumber = model.Pagination.PageNumber,
            TotalRecordCount = model.Pagination.TotalRecordCount,
            TotalPageCount = model.Pagination.TotalPageCount
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResult>> Save([FromBody] TInput input)
    {
        if (!await IsAdministratorAsync())
            return Forbid();

        var model = definition.CreateModel();
        model.Items.Add(new DbItem<TEntity>(definition.Entity(input), isNew: true));
        return await SaveModel(model);
    }

    [HttpPut("{id:int:min(1)}")]
    public async Task<ActionResult<ApiResult>> Update(int id, [FromBody] TInput input)
    {
        if (!await IsAdministratorAsync())
            return Forbid();

        var lookup = await FindExistingAsync(id);
        if (lookup.IsError)
            return Problem(Localizer["RecordOpenError"].Value);
        if (!lookup.Exists)
            return NotFound();

        var entity = definition.Entity(input);
        entity.Id = id;
        var model = definition.CreateModel();
        model.Items.Add(new DbItem<TEntity>(entity)
        {
            Operation = Operation.Update,
            Selected = true
        });
        return await SaveModel(model);
    }

    [HttpDelete("{id:int:min(1)}")]
    public async Task<ActionResult<ApiResult>> Delete(int id)
    {
        if (!await IsAdministratorAsync())
            return Forbid();

        var lookup = await FindExistingAsync(id);
        if (lookup.IsError)
            return Problem(Localizer["RecordOpenError"].Value);
        if (!lookup.Exists)
            return NotFound();

        var model = definition.CreateModel();
        model.Items.Add(new DbItem<TEntity>(new TEntity { Id = id })
        {
            Operation = Operation.Delete,
            Selected = true
        });
        return await SaveModel(model);
    }

    [HttpPost("batch")]
    public async Task<ActionResult<ApiResult>> Batch(
        [FromBody, MinLength(1), MaxLength(1000)] ApiChange<TInput>[] changes)
    {
        if (!await IsAdministratorAsync())
            return Forbid();

        if (changes.Any(change => change is null))
            return BadRequest(new ApiResult(Localizer["EmptyOperationInfo"].Value));
        var existingIds = changes.Where(change => change.Operation != Operation.Insert).Select(change => change.Id).ToArray();
        if (existingIds.Distinct().Count() != existingIds.Length)
            return BadRequest(new ApiResult(Localizer["DuplicateRecordOperation"].Value));
        var model = definition.CreateModel();
        foreach (var change in changes)
        {
            var entity = change.Value is null ? new TEntity() : definition.Entity(change.Value);
            entity.Id = change.Id;
            model.Items.Add(new DbItem<TEntity>(entity, change.Operation == Operation.Insert)
            {
                Operation = change.Operation,
                Selected = true
            });
        }
        return await SaveModel(model);
    }

    private async Task<ActionResult<ApiResult>> SaveModel(DbModel<TEntity> model)
    {
        var changes = model.Items
            .Where(row => row.Operation.HasValue)
            .Select(row => (Operation: row.Operation!.Value, Id: row.Item.Id))
            .ToArray();
        await provider.SetItemsAsync(model);
        foreach (var change in changes)
        {
            var userName = User.Identity?.Name ?? "Unknown";
            try
            {
                if (model.IsError)
                    logger.LogWarning("API {Operation} failed for {EntityType} {EntityId} by {UserName}",
                        change.Operation, typeof(TEntity).Name, change.Id, userName);
                else
                    logger.LogInformation("API {Operation} completed for {EntityType} {EntityId} by {UserName}",
                        change.Operation, typeof(TEntity).Name, change.Id, userName);
            }
            catch (Exception)
            {
                // A log provider failure must not turn a completed API write into HTTP 500.
            }
        }

        return model.IsError
            ? BadRequest(new ApiResult(Localizer["RecordSaveError"].Value))
            : Ok(new ApiResult(Localizer["RecordSaved"].Value));
    }

    private async Task<(bool Exists, bool IsError)> FindExistingAsync(int id)
    {
        var model = definition.CreateModel();
        model.Where[nameof(IBaseEntity.Id)] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await provider.GetItemsAsync(model);
        return (model.Items.Count > 0, model.IsError);
    }

    private async Task<bool> IsAdministratorAsync() =>
        (await access.GetRolesAsync(User))?.Contains("SystemAdmin") == true;

}
