using SkiaSharp;

namespace FileStorage;
// Dosya adları sunucuda üretilir; istemcinin yolu fiziksel dosya adı olarak kullanılmaz.
public sealed class FileUploadStore(ExternalFileStorageService storage)
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const int MaxFiles = 10;
    public async Task<UploadedFile> SaveAsync(Stream source, string name, CancellationToken token = default)
    {
        using var input = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, token)) > 0)
        {
            if (input.Length + read > MaxBytes)
                throw new InvalidOperationException("Dosya boyutu sınırı aşıldı.");
            await input.WriteAsync(buffer.AsMemory(0, read), token);
        }

        var extension = Path.GetExtension(name).ToLowerInvariant();
        byte[] bytes;
        string folder;
        if (extension is ".jpg" or ".jpeg" or ".png")
        {
            using var data = SKData.CreateCopy(input.ToArray());
            using var codec = SKCodec.Create(data) ?? throw new InvalidOperationException("Resim okunamadı.");
            var info = codec.Info;
            if (info.Width < 1 || info.Height < 1 || (long)info.Width * info.Height > 16_000_000)
                throw new InvalidOperationException("Resim boyutları uygun değil.");
            if (codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
                throw new InvalidOperationException("PNG veya JPEG resmi seçin.");
            using var bitmap = SKBitmap.Decode(data) ?? throw new InvalidOperationException("Resim çözümlenemedi.");
            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            bytes = encoded.ToArray();
            if (bytes.LongLength > MaxBytes)
                throw new InvalidOperationException("İşlenen resmin boyutu sınırı aşıldı.");
            extension = ".png";
            folder = "images";
        }
        else if (extension == ".pdf" && input.ToArray().AsSpan().StartsWith("%PDF-"u8))
        {
            bytes = input.ToArray();
            folder = "documents";
        }
        else
            throw new InvalidOperationException("PNG, JPEG veya PDF dosyası seçin.");
        var relative = folder + "/" + Guid.NewGuid().ToString("N") + extension;
        var path = storage.PhysicalPath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            await File.WriteAllBytesAsync(path, bytes, token);
        }
        catch
        {
            if (File.Exists(path))
                File.Delete(path);
            throw;
        }

        return new(storage.Url(relative), Path.GetFileName(name), bytes.LongLength);
    }

    public void Delete(string url)
    {
        var path = storage.FromUrl(url);
        // Yalnızca bu servisin ürettiği dosyalar silinebilir.
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _) || Path.GetExtension(path)is not (".png" or ".pdf"))
            throw new InvalidOperationException("Yönetilen bir dosya seçilmelidir.");
        if (File.Exists(path))
            File.Delete(path);
    }
}
