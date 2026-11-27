using DoAnTotNghiep.Features.Thesis.ViewModels;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using static DoAnTotNghiep.Features.Thesis.Services.ThesisWorkflowSupport;

namespace DoAnTotNghiep.Features.Thesis.Services;

public sealed record ThesisProgressContent(int SchemaVersion, int GroupId, int MilestoneId, int Version, int AuthorStudentId,
    DateTime SubmittedAt, string WorkCompleted, string Difficulties, string NextPlan, string ReportSha256, string? SourceSha256);
public sealed record ThesisFileBundle(string ReportKey, string? SourceKey);
public sealed class PrivateThesisFiles(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const int MaximumReportBytes = 20 * 1024 * 1024;
    public const int MaximumSourceBytes = 25 * 1024 * 1024;
    private string Root
    {
        get
        {
            var root = Path.GetFullPath(configuration["Thesis:FileDirectory"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "ThesisFiles"));
            var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot")).TrimEnd(Path.DirectorySeparatorChar);
            if (root.Equals(web, StringComparison.OrdinalIgnoreCase) || root.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Thesis storage must be outside wwwroot.");
            return root;
        }
    }
    private string Folder(string reportKey)
    {
        Require(Regex.IsMatch(reportKey, @"\Athesis/[a-f0-9]{32}/report\.pdf\z", RegexOptions.CultureInvariant), "Không tìm thấy tệp khóa luận.", 404);
        return Path.Combine(Root, reportKey.Split('/')[1]);
    }
    private static async Task<string> SaveOneAsync(IFormFile file, string path, bool pdf)
    {
        var limit = pdf ? MaximumReportBytes : MaximumSourceBytes;
        Require(file.Length > 8 && file.Length <= limit && Path.GetExtension(file.FileName).Equals(pdf ? ".pdf" : ".zip", StringComparison.OrdinalIgnoreCase),
            pdf ? "Báo cáo phải là PDF, tối đa 20 MiB." : "Mã nguồn phải là ZIP, tối đa 25 MiB.");
        await using var input = file.OpenReadStream(); var header = new byte[pdf ? 5 : 4];
        try { await input.ReadExactlyAsync(header); }
        catch (EndOfStreamException) { throw new ThesisWorkflowException("Tệp tải lên chưa đầy đủ."); }
        Require(pdf ? header.AsSpan().SequenceEqual("%PDF-"u8) : header[0] == 0x50 && header[1] == 0x4b && header[2] == 3 && header[3] == 4,
            "Nội dung tệp không đúng định dạng PDF/ZIP.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
        {
            hash.AppendData(header); await output.WriteAsync(header); long count = header.Length;
            var buffer = new byte[81920]; int read;
            while ((read = await input.ReadAsync(buffer)) > 0)
            {
                count += read; Require(count <= file.Length && count <= limit, "Tệp vượt giới hạn dung lượng.");
                hash.AppendData(buffer, 0, read); await output.WriteAsync(buffer.AsMemory(0, read));
            }
            Require(count == file.Length, "Tệp tải lên chưa đầy đủ.");
        }
        if (!pdf)
        {
            try
            {
                using var archive = ZipFile.OpenRead(path);
                Require(archive.Entries.Count is > 0 and <= 5000, "ZIP cần có từ 1 đến 5000 mục.");
                long expanded = 0;
                foreach (var entry in archive.Entries)
                {
                    var name = entry.FullName.Replace('\\', '/');
                    Require(name.Length <= 500 && !name.StartsWith('/') && !name.Contains(':') && !name.Split('/').Contains(".."), "ZIP có tên đường dẫn không hợp lệ.");
                    expanded = checked(expanded + entry.Length); Require(expanded <= 200L * 1024 * 1024, "Tổng dữ liệu ZIP vượt 200 MiB.");
                }
            }
            catch (InvalidDataException) { throw new ThesisWorkflowException("Nội dung ZIP không hợp lệ."); }
            catch (OverflowException) { throw new ThesisWorkflowException("Tổng dữ liệu ZIP vượt giới hạn."); }
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    public async Task<ThesisFileBundle> SaveAsync(ThesisReportForm form, int group, int milestone, int version, int author, DateTime at, bool final)
    {
        Require(form.Report is not null, "Chọn PDF báo cáo."); Require(!final || form.Source is not null, "Mốc cuối cần cả báo cáo PDF và mã nguồn ZIP.");
        var key = $"thesis/{Guid.NewGuid():N}/report.pdf"; var folder = Folder(key); Directory.CreateDirectory(folder);
        try
        {
            var reportHash = await SaveOneAsync(form.Report!, Path.Combine(folder, "report.pdf"), true);
            var sourceHash = form.Source is null ? null : await SaveOneAsync(form.Source, Path.Combine(folder, "source.zip"), false);
            var content = new ThesisProgressContent(1, group, milestone, version, author, at, form.WorkCompleted.Trim(), form.Difficulties.Trim(), form.NextPlan.Trim(), reportHash, sourceHash);
            await using var json = new FileStream(Path.Combine(folder, "progress.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true);
            await JsonSerializer.SerializeAsync(json, content);
            return new(key, sourceHash is null ? null : key.Replace("report.pdf", "source.zip", StringComparison.Ordinal));
        }
        catch { DeleteOwned(key); throw; }
    }
    public async Task<ThesisProgressContent?> ReadContentAsync(string key, int group, int milestone, int version, int author)
    {
        // Historical records are never interpreted as an arbitrary local or external URL.
        if (!Regex.IsMatch(key, @"\Athesis/[a-f0-9]{32}/report\.pdf\z", RegexOptions.CultureInvariant)) return null;
        var path = Path.Combine(Folder(key), "progress.json"); if (!File.Exists(path)) return null;
        try
        {
            Require(new FileInfo(path).Length <= 200000, "Nội dung tiến độ không hợp lệ.", 409);
            await using var input = File.OpenRead(path); var content = await JsonSerializer.DeserializeAsync<ThesisProgressContent>(input);
            Require(content is not null && content.SchemaVersion == 1 && content.GroupId == group && content.MilestoneId == milestone && content.Version == version && content.AuthorStudentId == author,
                "Nội dung tiến độ không khớp phiên bản bài nộp.", 409); return content;
        }
        catch (JsonException) { throw new ThesisWorkflowException("Không đọc được nội dung tiến độ. Cần đối chiếu bản sao lưu kho tệp.", 409); }
    }
    public async Task<FileStream?> OpenAsync(string reportKey, bool source, ThesisProgressContent content)
    {
        var path = Path.Combine(Folder(reportKey), source ? "source.zip" : "report.pdf"); if (!File.Exists(path)) return null;
        var hash = source ? content.SourceSha256 : content.ReportSha256; Require(hash is not null, "Không tìm thấy tệp.", 404);
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        try
        {
            var actual = Convert.ToHexString(await SHA256.HashDataAsync(stream));
            Require(string.Equals(actual, hash, StringComparison.Ordinal), "Tệp không khớp bản đã nộp. Cần đối chiếu kho lưu trữ.", 409);
            stream.Position = 0; return stream;
        }
        catch { await stream.DisposeAsync(); throw; }
    }
    public void DeleteOwned(string key)
    {
        var folder = Folder(key);
        foreach (var name in new[] { "progress.json", "report.pdf", "source.zip" }) { var file = Path.Combine(folder, name); if (File.Exists(file)) File.Delete(file); }
        if (Directory.Exists(folder)) Directory.Delete(folder); // Only this newly-created bundle; never recurse through a configured root.
    }
}
