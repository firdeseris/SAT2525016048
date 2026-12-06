using Microsoft.Extensions.FileProviders;
 
namespace FileStorage;
 
public sealed class ExternalFileStorageService : IDisposable

{

    public string RootPath { get; }

    public string StaticFilesRootPath { get; }

    public string AppDataRootPath { get; }

    public string LanguagesRootPath { get; }
 
    public const string RequestPath = "/uploads";

    public PhysicalFileProvider Provider { get; }
 
    public ExternalFileStorageService(IWebHostEnvironment environment, IConfiguration configuration)

    {

        // Göreceli kök, uygulamanın içerik klasörüne göre çözülür; site yolu ayardan değiştirilebilir.

        var configuredRoot = configuration["ExternalFileStorage:RootPath"]

            ?? Path.Combine("..", "Files", environment.ApplicationName);

        RootPath = Path.GetFullPath(configuredRoot, environment.ContentRootPath);

        StaticFilesRootPath = Path.Combine(RootPath, "StaticFiles");

        AppDataRootPath = Path.Combine(RootPath, "App_Data");

        LanguagesRootPath = Path.Combine(RootPath, "Languages");

        Directory.CreateDirectory(StaticFilesRootPath);

        Directory.CreateDirectory(AppDataRootPath);

        Directory.CreateDirectory(LanguagesRootPath);

        Provider = new(StaticFilesRootPath);
 
        // InitData yalnızca başlangıç kaynağıdır; mevcut kalıcı dosyalar korunur.

        var initialData = Path.Combine(environment.ContentRootPath, "InitData");

        SeedDirectory(Path.Combine(initialData, "App_Data"), AppDataRootPath);

        SeedDirectory(Path.Combine(initialData, "Languages"), LanguagesRootPath);

    }
 
    private static void SeedDirectory(string sourceRoot, string targetRoot)

    {

        if (!Directory.Exists(sourceRoot))

            return;

        foreach (var source in Directory.EnumerateFiles(sourceRoot, "*.json", SearchOption.AllDirectories))

        {

            var target = Path.Combine(targetRoot, Path.GetRelativePath(sourceRoot, source));

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            SeedFile(source, target);

        }

    }
 
    private static void SeedFile(string source, string target)

    {

        if (File.Exists(target))

            return;

        // İki container aynı anda başlarsa yalnızca tamamlanmış dosya görünür.

        var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try

        {

            File.Copy(source, temporary);

            try

            {

                File.Move(temporary, target);

            }

            catch (IOException)when (File.Exists(target))

            {

            }

        }

        finally

        {

            if (File.Exists(temporary))

                File.Delete(temporary);

        }

    }
 
    public string AppDataFile(string name) => Path.Combine(AppDataRootPath, Path.GetFileName(name));

    public string PhysicalPath(string relative)

    {

        if (Path.IsPathRooted(relative) || relative.Split('/', '\\').Any(x => x is "." or ".."))

            throw new InvalidOperationException("Geçersiz dosya yolu.");

        var path = Path.GetFullPath(Path.Combine(StaticFilesRootPath, relative));

        if (!path.StartsWith(StaticFilesRootPath + Path.DirectorySeparatorChar, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))

            throw new InvalidOperationException("Dosya statik klasör içinde olmalıdır.");

        return path;

    }
 
    public string Url(string relative) => RequestPath + "/" + string.Join('/', relative.Split('/').Select(Uri.EscapeDataString));

    public string FromUrl(string url)

    {

        if (!url.StartsWith(RequestPath + "/", StringComparison.Ordinal))

            throw new InvalidOperationException("Yerel dosya adresi bekleniyor.");

        return PhysicalPath(Uri.UnescapeDataString(url[(RequestPath.Length + 1)..]));

    }
 
    public void Dispose() => Provider.Dispose();

}

 