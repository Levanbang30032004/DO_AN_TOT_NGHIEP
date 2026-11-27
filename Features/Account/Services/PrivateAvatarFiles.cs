using System.Globalization;
using System.Text.RegularExpressions;
using SkiaSharp;

namespace DoAnTotNghiep.Features.Account.Services;

public sealed class ProfileRuleException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}

// Only normalized pixels are stored; uploaded names, metadata and payloads are discarded.
public sealed class PrivateAvatarFiles(IWebHostEnvironment environment, IConfiguration configuration, ILogger<PrivateAvatarFiles> logger)
{
    public const int MaximumBytes = 2 * 1024 * 1024;
    private string Root
    {
        get
        {
            var root = Path.GetFullPath(configuration["Account:AvatarDirectory"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "Avatars"));
            var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot")).TrimEnd(Path.DirectorySeparatorChar);
            if (root.Equals(web, StringComparison.OrdinalIgnoreCase) || root.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Avatar storage must be outside wwwroot.");
            return root;
        }
    }

    public static bool Owns(int userId, string? key) => userId > 0 && key is not null &&
        key.StartsWith("avatars/" + userId.ToString(CultureInfo.InvariantCulture) + "/", StringComparison.Ordinal) &&
        Regex.IsMatch(key, @"\Aavatars/[1-9][0-9]*/[a-f0-9]{32}\.png\z", RegexOptions.CultureInvariant);

    private string Resolve(int userId, string key)
    {
        if (!Owns(userId, key)) throw new ProfileRuleException("Không tìm thấy ảnh đại diện.", 404);
        return Path.Combine(Root, userId.ToString(CultureInfo.InvariantCulture), Path.GetFileName(key));
    }

    public async Task<string> SaveAsync(int userId, IFormFile? file, CancellationToken cancellationToken)
    {
        if (userId <= 0) throw new ProfileRuleException("Phiên đăng nhập không hợp lệ.", 403);
        if (file is null || file.Length <= 0) throw new ProfileRuleException("Vui lòng chọn ảnh JPG, PNG hoặc WebP.");
        if (file.Length > MaximumBytes) throw new ProfileRuleException("Ảnh đại diện tối đa 2 MB.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var mime = extension switch { ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", _ => "" };
        if (mime.Length == 0 || !file.ContentType.Equals(mime, StringComparison.OrdinalIgnoreCase) ||
            file.FileName.Contains('/') || file.FileName.Contains('\\'))
            throw new ProfileRuleException("Chỉ nhận ảnh JPG, PNG hoặc WebP với tên tệp hợp lệ.");

        using var buffer = new MemoryStream();
        await using (var input = file.OpenReadStream())
        {
            var chunk = new byte[81920];
            int count;
            while ((count = await input.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + count > MaximumBytes || buffer.Length + count > file.Length)
                    throw new ProfileRuleException("Ảnh đại diện vượt giới hạn dung lượng.");
                await buffer.WriteAsync(chunk.AsMemory(0, count), cancellationToken);
            }
        }
        if (buffer.Length != file.Length) throw new ProfileRuleException("Ảnh tải lên chưa đầy đủ.");
        using var data = SKData.CreateCopy(buffer.ToArray());
        using var codec = SKCodec.Create(data);
        if (codec is null) throw new ProfileRuleException("Tệp bị hỏng hoặc nội dung không phải ảnh hợp lệ.");
        var actualMime = codec.EncodedFormat switch { SKEncodedImageFormat.Jpeg => "image/jpeg", SKEncodedImageFormat.Png => "image/png", SKEncodedImageFormat.Webp => "image/webp", _ => "" };
        if (actualMime != mime) throw new ProfileRuleException("Nội dung ảnh không khớp với định dạng đã chọn.");
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || info.Width > 4096 || info.Height > 4096)
            throw new ProfileRuleException("Kích thước ảnh tối đa 4096 × 4096 pixel.");
        using var pixels = new SKBitmap(new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(pixels.Info, pixels.GetPixels()) != SKCodecResult.Success)
            throw new ProfileRuleException("Tệp bị hỏng hoặc nội dung không phải ảnh hợp lệ.");
        // Honor phone-camera EXIF orientation before stripping all uploaded metadata.
        var swap = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width = swap ? info.Height : info.Width;
        var height = swap ? info.Width : info.Height;
        var scale = Math.Min(1d, 512d / Math.Max(width, height));
        using var resized = new SKBitmap(new SKImageInfo(Math.Max(1, (int)(width * scale)), Math.Max(1, (int)(height * scale)), SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(resized))
        using (var source = SKImage.FromBitmap(pixels))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(resized.Width / (float)width, resized.Height / (float)height);
            switch (codec.EncodedOrigin)
            {
                case SKEncodedOrigin.TopRight: canvas.Translate(info.Width, 0); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.BottomRight: canvas.Translate(info.Width, info.Height); canvas.RotateDegrees(180); break;
                case SKEncodedOrigin.BottomLeft: canvas.Translate(0, info.Height); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.RightTop: canvas.Translate(info.Height, 0); canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightBottom: canvas.Translate(info.Height, info.Width); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.LeftBottom: canvas.Translate(0, info.Width); canvas.RotateDegrees(270); break;
            }
            canvas.DrawImage(source, new SKRect(0, 0, info.Width, info.Height), new SKSamplingOptions(SKFilterMode.Linear), null);
        }
        using var normalized = SKImage.FromBitmap(resized);
        using var encoded = normalized.Encode(SKEncodedImageFormat.Png, 100);
        var key = $"avatars/{userId.ToString(CultureInfo.InvariantCulture)}/{Guid.NewGuid():N}.png";
        var target = Resolve(userId, key);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        try
        {
            await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            await output.WriteAsync(encoded.ToArray(), cancellationToken);
            return key;
        }
        catch { Delete(userId, key); throw; }
    }

    public FileStream? Open(int userId, string? key)
    {
        if (!Owns(userId, key)) return null;
        try { return new FileStream(Resolve(userId, key!), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Delete(int userId, string? key)
    {
        if (!Owns(userId, key)) return;
        try { File.Delete(Resolve(userId, key!)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { logger.LogWarning("Không thể dọn một tệp ảnh đại diện không còn sử dụng."); }
    }
}
