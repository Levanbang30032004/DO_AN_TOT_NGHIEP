using System.Text.RegularExpressions;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed class PrivateInternshipFiles(IWebHostEnvironment environment, IConfiguration configuration)
{
    private string Root
    {
        get
        {
            var root = Path.GetFullPath(configuration["Internship:FileDirectory"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "InternshipFiles"));
            var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot")).TrimEnd(Path.DirectorySeparatorChar);
            if (root.Equals(web, StringComparison.OrdinalIgnoreCase) || root.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Internship file storage must be outside wwwroot.");
            return root;
        }
    }
    public async Task<string> SaveAsync(IFormFile file, string category, int maximumBytes)
    {
        InternshipSupport.Require(category is "cv" or "reports" or "self-found", "Loại tệp không hợp lệ.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var imageAllowed = category == "self-found";
        InternshipSupport.Require(file.Length is > 8 && file.Length <= maximumBytes &&
            (extension == ".pdf" || imageAllowed && extension is ".png" or ".jpg" or ".jpeg"),
            imageAllowed ? "Chỉ nhận PDF, PNG hoặc JPEG đúng giới hạn dung lượng." : "Chỉ nhận PDF đúng giới hạn dung lượng.");
        await using var input = file.OpenReadStream();
        var header = new byte[extension == ".pdf" ? 5 : 8];
        await input.ReadExactlyAsync(header);
        var valid = extension switch
        {
            ".pdf" => header.AsSpan().SequenceEqual("%PDF-"u8),
            ".png" => header.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            _ => header[0] == 255 && header[1] == 216 && header[2] == 255
        };
        InternshipSupport.Require(valid, "Nội dung tệp không khớp định dạng.");
        var key = $"internship/{category}/{Guid.NewGuid():N}{extension}";
        var target = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        try
        {
            await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            await output.WriteAsync(header);
            var buffer = new byte[81920];
            long count = header.Length;
            int read;
            while ((read = await input.ReadAsync(buffer)) > 0)
            {
                count += read;
                InternshipSupport.Require(count <= maximumBytes && count <= file.Length, "Tệp vượt giới hạn dung lượng.");
                await output.WriteAsync(buffer.AsMemory(0, read));
            }
            InternshipSupport.Require(count == file.Length, "Tệp tải lên chưa đầy đủ.");
            return key;
        }
        catch { DeleteOwned(key); throw; }
    }
    // Keys are immutable. Applications may retain a previous default CV indefinitely.
    public static bool IsOwnedCv(string? key) => key is not null && Regex.IsMatch(key,
        @"\Ainternship/cv/[a-f0-9]{32}\.pdf\z", RegexOptions.CultureInvariant);
    public IEnumerable<string> CvKeys() => Directory.Exists(Path.Combine(Root, "cv"))
        ? Directory.EnumerateFiles(Path.Combine(Root, "cv"), "*.pdf").Select(p => "internship/cv/" + Path.GetFileName(p)).Where(IsOwnedCv).ToArray()
        : [];
    private string Resolve(string key)
    {
        InternshipSupport.Require(Regex.IsMatch(key, @"\Ainternship/(?:(?:cv|reports)/[a-f0-9]{32}\.pdf|self-found/[a-f0-9]{32}\.(?:pdf|png|jpe?g))\z", RegexOptions.CultureInvariant), "Không tìm thấy tệp.", 404);
        return Path.Combine(Root, key["internship/".Length..].Replace('/', Path.DirectorySeparatorChar));
    }
    public FileStream? Open(string key)
    {
        var path = Resolve(key);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
    }
    public void DeleteOwned(string key)
    {
        var path = Resolve(key);
        if (File.Exists(path)) File.Delete(path);
    }
}
