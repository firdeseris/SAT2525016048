using ApiServices;
using Entities;

namespace FileStorage;

// Dosya yolu güncellemesi diğer alanları değiştirmez; eski değer eşzamanlılık kontrolünde kullanılır.
public abstract class EntityImageService<T>(ApiService api)
    where T : IBaseEntity
{
    protected ApiService Api { get; } = api;
    protected abstract string Route { get; }
    public abstract string? GetPath(T entity);
    public abstract void SetPath(T entity, string? path);

    public Task<ImagePathSaveResult> SaveAsync(int id, string? imagePath) =>
        Api.PostAsync<ImagePathSaveResult>(
            $"{Route}/{id}/image",
            new ImagePathSaveRequest(imagePath));
}
