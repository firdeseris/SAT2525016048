using DbContexts;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace DbProviders;

public sealed class RequestImagePathReader(IDbContextFactory<XDbContext> contextFactory)
{
    public async Task EnrichAsync(IReadOnlyCollection<ServiceRequest> requests)
    {
        var ids = requests.Select(request => request.Id).Distinct().ToArray();
        if (ids.Length == 0)
            return;

        await using var db = await contextFactory.CreateDbContextAsync();
        var imagePaths = await db.Requests
            .AsNoTracking()
            .Where(request => ids.Contains(request.Id))
            .ToDictionaryAsync(request => request.Id, request => request.ImagePath);

        foreach (var request in requests)
            if (imagePaths.TryGetValue(request.Id, out var imagePath))
                request.ImagePath = imagePath;
    }
}
