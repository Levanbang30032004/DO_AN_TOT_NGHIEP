using System.Security.Cryptography;
using System.Security.Principal;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Data.SqlClient;

namespace DoAnTotNghiep.Features.Shared.Services;

public sealed record ReleaseStorage(string Name, string Path, bool Exists, bool PrivatePath,
    bool OutsideDeployment, bool ReparsePoint, int Files);
public sealed record ReleaseInspection(string Environment, string Identity, string ContentRoot,
    string? Server, string? Database, bool SqlConnected, bool SchemaVerified, bool Stage3Enabled,
    bool WorkflowEnabled, bool PreferencesEnabled, bool PreferenceAllocationEnabled,
    string ProtectionApplication, string? KeyDirectory, int ExistingKeys, bool KeysDecryptable,
    bool SchoolPlanExists, bool SchoolPlanDecryptable, IReadOnlyList<ReleaseStorage> Storage,
    IReadOnlyList<string> Warnings)
{
    // Acceptance and activation are owner decisions, never inferred by this command.
    public bool OwnerActivationVerified => false;
    public bool ReadOnly => true;
}

public static class ReleaseReadiness
{
    public static async Task<ReleaseInspection> InspectAsync(IServiceProvider services,
        IWebHostEnvironment environment, IConfiguration configuration)
    {
        var warnings = new List<string>();
        var source = configuration.GetConnectionString("DefaultConnection");
        string? server = null, database = null; var connected = false; var schema = false;
        try
        {
            var target = new SqlConnectionStringBuilder(source ?? "");
            server = target.DataSource; database = target.InitialCatalog;
            if (database is not ("DO_AN_TOT_NGHIEP" or "DO_AN_STAGE1_TEST_STAGE3_20261128"))
                throw new InvalidOperationException("Unreviewed database");
            await using var sql = new SqlConnection(target.ConnectionString);
            await sql.OpenAsync();
            await using var command = sql.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            connected = string.Equals((string?)await command.ExecuteScalarAsync(), database, StringComparison.Ordinal);
            await Stage3SchemaVerifier.VerifyAsync(target.ConnectionString,
                configuration.GetValue<bool>("Internship:SelfFound:Enabled"), environment.EnvironmentName);
            schema = true;
        }
        catch (Exception e) when (e is SqlException or InvalidOperationException or ArgumentException)
        {
            warnings.Add("Không xác minh được SQL/schema; kiểm đúng server/database và quyền kết nối. Không ghi hoặc chạy migration.");
        }

        var root = Path.GetFullPath(environment.ContentRootPath);
        var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(root, "wwwroot"));
        var storage = new List<ReleaseStorage>();
        static bool Within(string path, string parent) => path.Equals(parent, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(parent.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        void Storage(string name, string? configured, string fallback)
        {
            try
            {
                var path = Path.GetFullPath(configured ?? Path.Combine(root, "App_Data", fallback));
                var exists = Directory.Exists(path); var reparse = false;
                for (var ancestor = path; !string.IsNullOrEmpty(ancestor); ancestor = Path.GetDirectoryName(ancestor))
                    if ((Directory.Exists(ancestor) || File.Exists(ancestor)) &&
                        (File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0) { reparse = true; break; }
                var privatePath = !Within(path, web) && !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(p => p.Equals("artifacts", StringComparison.OrdinalIgnoreCase) || p.Equals("bin", StringComparison.OrdinalIgnoreCase) || p.Equals("obj", StringComparison.OrdinalIgnoreCase));
                // No recursive traversal of reparse points, no writes or permission probes.
                var count = exists && !reparse ? Directory.EnumerateFiles(path, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Count() : 0;
                storage.Add(new(name, path, exists, privatePath, !Within(path, root), reparse, count));
                if (!privatePath || reparse) warnings.Add($"Đường dẫn {name} chưa an toàn; giữ chặn workflow liên quan.");
                if (environment.IsProduction() && Within(path, root)) warnings.Add($"{name} đang nằm trong thư mục triển khai; cần cấu hình kho bền vững đã đối chiếu trước cập nhật.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            { warnings.Add($"Không kiểm được đường dẫn/quyền đọc của {name}."); }
        }
        Storage("InternshipFiles", configuration["Internship:FileDirectory"], "InternshipFiles");
        Storage("ThesisFiles", configuration["Thesis:FileDirectory"], "ThesisFiles");
        Storage("Avatars", configuration["Account:AvatarDirectory"], "Avatars");
        Storage("Supervision", configuration["Supervision:DraftDirectory"], "Supervision");

        var keyDirectory = configuration["Account:DataProtectionKeyDirectory"];
        if (string.IsNullOrWhiteSpace(keyDirectory))
        {
            if (OperatingSystem.IsWindows()) keyDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASP.NET", "DataProtection-Keys");
            warnings.Add("Key ring ứng dụng chưa cấu hình đường dẫn tường minh. Đường dẫn mặc định phụ thuộc identity; không được tạo keys thay thế khi di chuyển.");
        }
        var keys = 0; var decryptable = false;
        try
        {
            if (!string.IsNullOrWhiteSpace(keyDirectory) && Directory.Exists(keyDirectory) && Directory.EnumerateFiles(keyDirectory, "key-*.xml").Any())
            {
                var manager = services.GetRequiredService<IKeyManager>();
                var existing = manager.GetAllKeys(); keys = existing.Count;
                decryptable = keys > 0 && existing.All(k => k.CreateEncryptor() != null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or InvalidOperationException)
        { warnings.Add("Tài khoản hiện tại chưa giải mã được key ring. Không xóa keys hoặc dùng tài khoản khác để khẳng định đã đạt."); }
        if (!decryptable) warnings.Add("Chưa có bằng chứng giải mã key ring bằng identity hiện tại; chưa đủ điều kiện kích hoạt.");
        var planExists = storage.FirstOrDefault(s => s.Name == "Supervision") is { } supervision && File.Exists(Path.Combine(supervision.Path, "school-plan.dat"));
        var planReadable = false;
        if (planExists && decryptable)
            try
            {
                using var scope = services.CreateScope();
                planReadable = scope.ServiceProvider.GetRequiredService<SupervisionDraftStore>().Read() != null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException or System.Text.Json.JsonException)
            { warnings.Add("school-plan.dat không giải mã được trong cấu hình hiện tại; giữ nguyên tệp để đối chiếu."); }

        var workflowEnabled = false; var preferencesEnabled = false;
        if (connected)
        {
            using var sql = new SqlConnection(source);
            var workflow = services.GetRequiredService<SupervisionWorkflowDeployment>().Check(sql);
            var preferences = services.GetRequiredService<InternshipPreferenceDeployment>().Check(sql);
            workflowEnabled = workflow.Enabled; preferencesEnabled = preferences.Enabled;
            if (configuration.GetValue<bool>("Supervision:Workflow:Enabled") && !workflow.Enabled) warnings.Add(workflow.Message);
            if (configuration.GetValue<bool>("Internship:Preferences:Enabled") && !preferences.Enabled) warnings.Add(preferences.Message);
        }
        warnings.Add("Kiểm này chỉ chứng minh quyền đọc/giải mã của identity đang chạy, không xác nhận ACL ghi, identity IIS khác máy, HTTPS, backup phục hồi hoặc nghiệm thu của chủ dự án.");
        var identity = OperatingSystem.IsWindows() ? WindowsIdentity.GetCurrent().Name : Environment.UserName;
        return new(environment.EnvironmentName, identity, root, server, database, connected, schema,
            configuration.GetValue<bool>("Stage3:Enabled"), workflowEnabled, preferencesEnabled,
            preferencesEnabled && configuration.GetValue<bool>("Internship:PreferenceAllocation:Enabled"),
            configuration["Account:DataProtectionApplicationName"] ?? "DoAnTotNghiep", keyDirectory, keys,
            decryptable, planExists, planReadable, storage, warnings);
    }
}
