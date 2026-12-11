using System.Text.Json;
using System.Text.RegularExpressions;

namespace Navigation;

public sealed class NavMenuService(FileStorage.ExternalFileStorageService storage) : IDisposable
{
    public const string SystemAdmin = "SystemAdmin";
    public static bool IsManagementUrl(string url)
        => NormalizeUrl(url) is "manage/nav-menu-items" or "manage/users" or "manage/languages" or "students-api" or "students-upload";

    private readonly string filePath = storage.AppDataFile("NavMenuItems.json");
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private List<NavMenuItem>? cached;
    private DateTime lastWrite;

    public event Action? Changed;
    internal void NotifyChanged() => Changed?.Invoke();

    public async Task<List<NavMenuItem>> GetItemsAsync()
    {
        await gate.WaitAsync();
        try
        {
            var stamp = File.GetLastWriteTimeUtc(filePath);
            if (cached is null || stamp != lastWrite)
            {
                // Eksik veya bozuk dosyada erişim açılmaz; hata düzeltilene kadar istek başarısız olur.
                var items = JsonSerializer.Deserialize<List<NavMenuItem>>(
                    await File.ReadAllTextAsync(filePath), jsonOptions)
                    ?? throw new InvalidOperationException("The menu file must contain a JSON array.");
                Validate(items);
                cached = items.OrderBy(x => x.Order).ThenBy(x => x.Id).ToList();
                lastWrite = stamp;
            }
            return cached.Select(x => x.Copy()).ToList();
        }
        finally { gate.Release(); }
    }

    // Yalnızca yetki kontrolü yapan UserAdministrationService üzerinden çağrılır.
    internal async Task SaveAsync(List<NavMenuItem> items)
    {
        items = items.Select(x => x.Copy()).ToList();
        Validate(items);
        await gate.WaitAsync();
        var temporaryPath = filePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            await File.WriteAllTextAsync(temporaryPath, JsonSerializer.Serialize(items, jsonOptions));
            File.Move(temporaryPath, filePath, overwrite: true);
            cached = null;
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            gate.Release();
        }
        NotifyChanged();
    }

    public static string NormalizeUrl(string url) => url.Trim().Trim('/').ToLowerInvariant();

    public static bool CanAccess(NavMenuItem? item, IReadOnlySet<string>? roles)
    {
        if (roles?.Contains(SystemAdmin) == true) return true;
        if (item is null || IsManagementUrl(item.Url)) return false;
        return item.AllowAnonymous || roles is not null &&
            (item.Roles.Length == 0 || item.Roles.Any(roles.Contains));
    }

    private static void Validate(List<NavMenuItem> items)
    {
        foreach (var item in items)
        {
            item.Group = (item.Group ?? "").Trim();
            item.Text = (item.Text ?? "").Trim();
            item.Icon ??= "";
            item.Url = NormalizeUrl(item.Url ?? "");
            item.Roles = (item.Roles ?? []).Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (item.Id <= 0 || item.Text.Length is 0 or > 100)
                throw new InvalidOperationException("Menu IDs must be positive and titles must contain 1-100 characters.");
            if (!Regex.IsMatch(item.Url, @"^[a-z0-9_/-]*$") || item.Url.Contains("//"))
                throw new InvalidOperationException("The URL must be an internal page path.");
            if (!Regex.IsMatch(item.Color ?? "", "^#[0-9a-fA-F]{6}$"))
                throw new InvalidOperationException("The color must use the #RRGGBB format.");
            if (item.AllowAnonymous && item.Roles.Length > 0)
                throw new InvalidOperationException("Public menu items cannot have role restrictions.");
            if (IsManagementUrl(item.Url))
            {
                item.AllowAnonymous = false;
                item.ShowInMenu = true;
                item.Roles = [SystemAdmin];
            }
        }
        if (items.Select(x => x.Id).Distinct().Count() != items.Count ||
            items.Select(x => x.Url).Distinct().Count() != items.Count)
            throw new InvalidOperationException("Menu IDs and URLs must be unique.");
        foreach (var url in new[] { "manage/nav-menu-items", "manage/users" })
            if (!items.Any(x => x.Url == url))
                throw new InvalidOperationException("Management menu items cannot be deleted or have their URLs changed.");
    }

    public void Dispose() => gate.Dispose();
}