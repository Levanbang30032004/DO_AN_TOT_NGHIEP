using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace DoAnTotNghiep.Areas.Admin.Services;

public sealed record StudentMailRecipient(int UserId, string Code, string FullName, string ClassName,
    string Email, string PasswordVersion);
public sealed record StudentMailBatch(Guid Id, int Owner, DateTimeOffset CreatedAt,
    StudentMailRecipient[] Recipients, DateTimeOffset? QueuedAt = null);
public enum StudentMailStatus { Unsent, Pending, Sending, Accepted, Failed, Uncertain, Skipped }
public sealed record StudentMailDelivery(StudentMailStatus Status, int Attempts = 0, DateTimeOffset? DueAt = null,
    Guid? LinkVersion = null, DateTimeOffset? AcceptedAt = null, DateTimeOffset? PasswordSetAt = null, int CycleAttempts = 0);

public sealed class StudentAccountMailStore(IDataProtectionProvider protection, IWebHostEnvironment environment,
    IConfiguration configuration, TimeProvider clock)
{
    private readonly IDataProtector protector = protection.CreateProtector(
        "DoAnTotNghiep.NewStudentMail.Store.v1", environment.EnvironmentName);
    public bool Enabled => configuration.GetValue<bool>("StudentAccountEmail:Enabled");
    public static readonly TimeSpan BatchLifetime = TimeSpan.FromDays(7);
    private string Root
    {
        get
        {
            var directory = configuration["StudentAccountEmail:Directory"];
            if (!Enabled || string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory))
                throw new InvalidOperationException("Chưa cấu hình kho email riêng tư.");
            var root = Path.Combine(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)), environment.EnvironmentName);
            var web = Path.TrimEndingDirectorySeparator(Path.GetFullPath(
                environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot")));
            if (root.Equals(web, StringComparison.OrdinalIgnoreCase) ||
                root.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Kho email phải nằm ngoài wwwroot.");
            for (var current = new DirectoryInfo(root); current is not null; current = current.Parent)
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Đường dẫn kho email không được chứa liên kết thư mục.");
            return root;
        }
    }

    public bool Configured
    {
        get
        {
            if (!Enabled) return false;
            try { _ = Root; return true; }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException)
            { return false; }
        }
    }

    public async Task<FileStream> LockAsync(CancellationToken cancellation = default)
    {
        var path = Path.Combine(Directory.CreateDirectory(Root).FullName, ".store.lock");
        for (var attempt = 0; ; attempt++)
        {
            cancellation.ThrowIfCancellationRequested();
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (attempt < 100) { await Task.Delay(50, cancellation); }
        }
    }

    // One sender per spool. A process exit releases this lease, including on Windows.
    public FileStream? TryBecomeSender()
    {
        var path = Path.Combine(Directory.CreateDirectory(Root).FullName, ".sender.lock");
        try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return null; }
    }

    public Guid Create(int owner, StudentMailRecipient[] recipients)
    {
        var batch = new StudentMailBatch(Guid.NewGuid(), owner, clock.GetUtcNow(), recipients);
        Write(Path.Combine(Root, batch.Id.ToString("N"), "batch.dat"), batch);
        return batch.Id;
    }

    public StudentMailBatch? ReadBatch(Guid id) => Read<StudentMailBatch>(BatchPath(id, "batch.dat"));
    public void SaveBatch(StudentMailBatch batch) => Write(BatchPath(batch.Id, "batch.dat"), batch);
    public bool IsCurrent(StudentMailBatch batch) => batch.CreatedAt + BatchLifetime > clock.GetUtcNow();

    public IEnumerable<Guid> BatchIds()
    {
        if (!Directory.Exists(Root)) yield break;
        foreach (var directory in Directory.EnumerateDirectories(Root))
            if (Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) yield return id;
    }

    public StudentMailDelivery ReadDelivery(StudentMailBatch batch, int userId) =>
        Read<StudentMailDelivery>(BatchPath(batch.Id, $"{userId}.dat")) ??
        new(batch.QueuedAt is null ? StudentMailStatus.Unsent : StudentMailStatus.Pending, DueAt: batch.QueuedAt);

    public void SaveDelivery(Guid id, int userId, StudentMailDelivery delivery) =>
        Write(BatchPath(id, $"{userId}.dat"), delivery);

    private string BatchPath(Guid id, string name) => Path.Combine(Root, id.ToString("N"), name);

    private T? Read<T>(string path) where T : class
    {
        try
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (input.Length > 16 * 1024 * 1024) throw new InvalidDataException("Tệp hàng đợi vượt giới hạn.");
            var bytes = new byte[checked((int)input.Length)];
            input.ReadExactly(bytes);
            return JsonSerializer.Deserialize<T>(protector.Unprotect(bytes))
                ?? throw new InvalidDataException("Không đọc được dữ liệu hàng đợi.");
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private void Write<T>(string path, T value)
    {
        var bytes = protector.Protect(JsonSerializer.SerializeToUtf8Bytes(value));
        if (bytes.Length > 16 * 1024 * 1024) throw new InvalidDataException("Tệp hàng đợi vượt giới hạn.");
        var folder = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if ((folder.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Thư mục hàng đợi không hợp lệ.");
        var temporary = Path.Combine(folder.FullName, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
