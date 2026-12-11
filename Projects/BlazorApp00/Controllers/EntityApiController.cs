using System.ComponentModel.DataAnnotations;
using ApiServices;
using DbModels;
using DbProviders;
using Entities;
using Enums;
using Microsoft.AspNetCore.Mvc;

namespace Controllers;

// Somut controller yalnızca Route ve tablo tanımını seçer; eylemler miras alınır.
public abstract class EntityApiController<TEntity, TInput, TRow>(
    IDbProvider<TEntity> provider,
    EntityApiDefinition<TEntity, TInput, TRow> definition) : ControllerBase
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    [HttpGet]
    public async Task<ActionResult<TRow[]>> List([FromQuery] string? search)
    {
        var model = definition.CreateModel();
        model.Pagination.PageSize = 100;
        model.Where[definition.SearchField] = search ?? "";
        await provider.GetItemsAsync(model);
        return model.IsError ? Problem("Kayıtlar okunamadı.") : Ok(model.Items.Select(row => definition.Row(row.Item)).ToArray());
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<TRow>> One(int id)
    {
        var model = definition.CreateModel();
        model.Where["Id"] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await provider.GetItemsAsync(model);
        if (model.IsError)
            return Problem("Kayıt okunamadı.");
        var row = model.Items.FirstOrDefault();
        return row is null ? NotFound() : Ok(definition.Row(row.Item));
    }

    [HttpPost("query")]
    public async Task<ActionResult<ApiPage<TRow>>> Query(ApiQuery query)
    {
        var order = query.OrderBy.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (order.Length != 2 || !definition.Fields.Contains(order[0]) || order[1] is not ("ASC" or "DESC")
            || query.Where.Any(filter => !definition.Fields.Contains(filter.Key) || filter.Value is null || filter.Value.Length > 4000))
            return BadRequest(new ApiResult("Geçersiz filtre veya sıralama."));

        var model = definition.CreateModel();
        model.Pagination.PageNumber = query.PageNumber;
        model.Pagination.PageSize = query.PageSize;
        model.Pagination.OrderBy = string.Join(' ', order);
        foreach (var filter in query.Where)
            model.Where[filter.Key] = filter.Value;
        await provider.GetItemsAsync(model);
        if (model.IsError)
            return Problem("Kayıtlar okunamadı.");
        return Ok(new ApiPage<TRow>
        {
            Items = model.Items.Select(row => definition.Row(row.Item)).ToArray(),
            PageNumber = model.Pagination.PageNumber,
            TotalRecordCount = model.Pagination.TotalRecordCount,
            TotalPageCount = model.Pagination.TotalPageCount
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResult>> Save(TInput input)
    {
        var model = definition.CreateModel();
        model.Items.Add(new DbItem<TEntity>(definition.Entity(input), isNew: true));
        return await SaveModel(model);
    }

    [HttpPost("batch")]
    public async Task<ActionResult<ApiResult>> Batch(
        [FromBody, MinLength(1), MaxLength(1000)] ApiChange<TInput>[] changes)
    {
        if (changes.Any(change => change is null))
            return BadRequest(new ApiResult("İşlem bilgisi boş olamaz."));
        var existingIds = changes.Where(change => change.Operation != Operation.Insert).Select(change => change.Id).ToArray();
        if (existingIds.Distinct().Count() != existingIds.Length)
            return BadRequest(new ApiResult("Aynı kayıt için birden fazla işlem gönderilemez."));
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
        await provider.SetItemsAsync(model);
        return model.IsError
            ? BadRequest(new ApiResult("Kayıt yapılamadı."))
            : Ok(new ApiResult("Kayıt işlemleri kaydedildi."));
    }
}
