using Authorization;
using DbModels;
using Entities;
using Enums;

namespace ApiServices;

public abstract class EntityApiService<TEntity, TInput, TRow>(
    ApiService api,
    OperationAuthorization authorization,
    EntityApiDefinition<TEntity, TInput, TRow> definition)
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    protected ApiService Api => api;
    protected OperationAuthorization Authorization => authorization;

    public async Task GetItemsAsync(IDbModel<TEntity> model)
    {
        if (model.IsBusy)
        {
            return;
        }

        model.IsBusy = true;
        model.Message = null;
        model.IsError = false;
        try
        {
            await authorization.RequireAdministratorAsync();
            await ReadAsync(model);
        }
        catch (Exception ex)
        {
            model.IsError = true;
            model.Message = ex.Message;
        }
        finally
        {
            model.IsBusy = false;
        }
    }

    public async Task SetItemsAsync(IDbModel<TEntity> model)
    {
        if (model.IsBusy || !model.HasChanges)
        {
            return;
        }

        model.IsBusy = true;
        model.IsError = false;
        model.Message = null;
        var saved = false;
        try
        {
            await authorization.RequireAdministratorAsync();
            var changes = model.Items
                .Where(row => row.Operation.HasValue)
                .Select(row => Change(row.Item, row.Operation!.Value))
                .ToArray();

            var result = await api.PostAsync<ApiResult>(definition.Route + "/batch", changes);
            saved = true;
            // Kaydedilen eklemeler, yenileme hatasında tekrar gönderilmez.
            model.Items.Clear();
            await ReadAsync(model);
            model.Message = result.Message;
        }
        catch (Exception ex)
        {
            model.IsError = true;
            model.Message = saved
                ? "Kayıt tamamlandı; liste yenilenemedi. Listeyi yeniden yükleyin. " + ex.Message
                : ex.Message;
        }
        finally
        {
            model.IsBusy = false;
        }
    }

    private async Task ReadAsync(IDbModel<TEntity> model)
    {
        var query = new ApiQuery
        {
            PageNumber = model.Pagination.PageNumber,
            PageSize = model.Pagination.PageSize,
            OrderBy = model.Pagination.OrderBy,
            Where = new Dictionary<string, string>(model.Where)
        };
        var page = await api.PostAsync<ApiPage<TRow>>(definition.Route + "/query", query);

        model.Items = page.Items
            .Select(row => new DbItem<TEntity>(definition.EntityFromRow(row)))
            .ToList();
        model.Pagination.PageNumber = page.PageNumber;
        model.Pagination.TotalRecordCount = page.TotalRecordCount;
        model.Pagination.TotalPageCount = page.TotalPageCount;
    }

    public async Task<TEntity> GetAsync(int id)
    {
        await authorization.RequireAdministratorAsync();
        var row = await api.GetAsync<TRow>(definition.Route + "/" + id);
        return definition.EntityFromRow(row);
    }

    public async Task<ApiResult> SaveAsync(TEntity entity, Operation operation)
    {
        await authorization.RequireAdministratorAsync();
        if (operation == Operation.Insert)
        {
            return await api.PostAsync<ApiResult>(definition.Route, definition.Input(entity));
        }

        return await api.PostAsync<ApiResult>(definition.Route + "/batch", new[]
        {
            Change(entity, operation)
        });
    }

    private ApiChange<TInput> Change(TEntity entity, Operation operation) => new()
    {
        Id = operation == Operation.Insert ? 0 : entity.Id,
        Operation = operation,
        Value = operation == Operation.Delete ? null : definition.Input(entity)
    };
}
