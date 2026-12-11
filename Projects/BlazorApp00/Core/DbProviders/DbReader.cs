using DbModels;

namespace DbProviders;

public static class DbReader
{
    public static async Task<T[]> ReadSelectedAsync<T>(IDbProvider<T> provider, string procedure, IEnumerable<int> ids)
    {
        var result = new List<T>();
        // Filtre uzunluğu ve sayfa sınırları içinde kalmak için kimlikleri gruplar halinde oku.
        foreach (var group in ids.Distinct().Chunk(200))
        {
            var model = new DbModel<T> { GetProcedure = procedure };
            model.Pagination.PageSize = group.Length;
            model.Where["Id"] = string.Join(',', group);
            await provider.GetItemsAsync(model);
            EnsureSuccess(model);
            result.AddRange(model.Items.Select(row => row.Item));
        }
        return result.ToArray();
    }

    public static async Task<T[]> ReadAllAsync<T>(IDbProvider<T> provider, string procedure)
    {
        var model = new DbModel<T> { GetProcedure = procedure };
        model.Pagination.PageSize = 1000;
        var result = new List<T>();
        do
        {
            await provider.GetItemsAsync(model);
            EnsureSuccess(model);
            result.AddRange(model.Items.Select(row => row.Item));
            model.Pagination.PageNumber++;
        }
        while (model.Pagination.PageNumber <= model.Pagination.TotalPageCount);
        return result.ToArray();
    }

    private static void EnsureSuccess<T>(IDbModel<T> model)
    {
        if (model.IsError)
            throw new InvalidOperationException("Veriler okunamadı.");
    }
}
