using System.Text.Json;
using Authorization;
using Entities;
using UnitOfWorks;

namespace FileStorage;

// Dosya yolu güncellemesi diğer alanları değiştirmez; eski değer eşzamanlılık kontrolünde kullanılır.
public abstract class EntityImageService<T>(IUnitOfWork uow, OperationAuthorization authorization)
    where T : IBaseEntity
{
    protected abstract string SaveProcedure { get; }
    protected virtual string PathField => "ImagePath";
    public abstract string? GetPath(T entity);
    public abstract void SetPath(T entity, string? path);

    public async Task<bool> SaveAsync(int id, string? imagePath, string? originalImagePath)
    {
        await authorization.RequireAdministratorAsync();
        var value = new Dictionary<string, object?>
        {
            [nameof(IBaseEntity.Id)] = id,
            [PathField] = imagePath,
            ["Original" + PathField] = originalImagePath
        };
        using var result = await uow.ExecuteAsync(SaveProcedure, [("@Values", JsonSerializer.Serialize(new[] { value }))]);
        return result.Rows.Count == 1 && Convert.ToInt32(result.Rows[0]["AffectedCount"]) == 1;
    }
}
