using FileStorage;
using SkiaSharp;

namespace Reports;

public sealed class ReportImageReader(ExternalFileStorageService storage, IWebHostEnvironment environment)
{
    public byte[]? ReadPicture(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return null;
        }

        try
        {
            var path = storage.FromUrl(imagePath);
            var file = new FileInfo(path);
            if (!file.Exists || file.Length > FileUploadStore.MaxBytes)
            {
                return null;
            }

            using var data = SKData.CreateCopy(File.ReadAllBytes(path));
            using var codec = SKCodec.Create(data);
            if (codec is null || (long)codec.Info.Width * codec.Info.Height > 16_000_000)
            {
                return null;
            }

            using var bitmap = SKBitmap.Decode(data);
            if (bitmap is null)
            {
                return null;
            }

            // Küçük rapor hücresi için tam boy resim yerine önizleme üret.
            var scale = Math.Min(1, 128d / Math.Max(bitmap.Width, bitmap.Height));
            var size = new SKImageInfo(Math.Max(1, (int)Math.Round(bitmap.Width * scale)), Math.Max(1, (int)Math.Round(bitmap.Height * scale)));
            using var thumbnail = bitmap.Resize(size, new SKSamplingOptions(SKFilterMode.Linear));
            using var image = SKImage.FromBitmap(thumbnail ?? bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
            return encoded.ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            // Eksik, bozuk veya çalışma klasörü dışındaki resim raporu engellemez.
            return null;
        }
    }

    public string? ReadPlaceholder()
    {
        var file = environment.WebRootFileProvider.GetFileInfo("images/no-image.svg");
        if (!file.Exists)
        {
            return null;
        }

        try
        {
            using var stream = file.CreateReadStream();
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
