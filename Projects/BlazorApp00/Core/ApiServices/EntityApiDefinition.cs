using System.Text.Json;
using System.Text.Json.Nodes;
using DbModels;
using Entities;

namespace ApiServices;

// Yordamlar ve yazılabilir alanlar sunucu tarafında tanımlanır; istemciden alınmaz.
public abstract class EntityApiDefinition<TEntity, TInput, TRow>
    where TEntity : IBaseEntity, new()
    where TInput : class
{
    public abstract string Route { get; }
    public abstract string GetProcedure { get; }
    public abstract string SetProcedure { get; }
    public abstract string SearchField { get; }
    public abstract IReadOnlyList<string> Fields { get; }
    public abstract TInput Input(TEntity entity);
    public abstract TEntity Entity(TInput input);
    public abstract TEntity EntityFromRow(TRow row);
    public abstract TRow Row(TEntity entity);

    public DbModel<TEntity> CreateModel() => new()
    {
        GetProcedure = GetProcedure,
        SetProcedure = SetProcedure,
        // Görsel ve denetim alanları genel kaydetme işlemine dahil edilmez.
        SetValue = SaveValue
    };

    private object SaveValue(TEntity entity)
    {
        var value = JsonSerializer.SerializeToNode(Input(entity)) as JsonObject
            ?? throw new InvalidOperationException("İşlem verisi JSON nesnesi olmalıdır.");
        value[nameof(IBaseEntity.Id)] = entity.Id;
        return value;
    }
}
