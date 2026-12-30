using ApiServices;
using Authorization;

namespace FileStorage;

public sealed class UploadFileService(FileUploadStore store, ApiService api, OperationAuthorization authorization)
{
    public async Task<UploadedFile> UploadAsync(Stream content, string name, bool useApi, CancellationToken token = default)
    {
        await authorization.RequireAdministratorAsync();
        if (!useApi)
            return await store.SaveAsync(content, name, token);
        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(content), "file", Path.GetFileName(name));
        return await api.SendAsync<UploadedFile>(HttpMethod.Post, "api/files", form, token);
    }

    public async Task DeleteAsync(string url, bool useApi)
    {
        await authorization.RequireAdministratorAsync();
        if (useApi)
            await api.SendAsync<ApiResult>(
                HttpMethod.Delete,
                "api/files?url=" + Uri.EscapeDataString(url));
        else
            store.Delete(url);
    }
}
