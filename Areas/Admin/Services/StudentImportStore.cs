using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Mỗi Admin giữ tối đa một bản xem trước trong 15 phút. Khởi động lại ứng dụng
// thì cần tải Excel lại; không lưu file tải lên hoặc thông tin sinh viên vào cookie.
public sealed class StudentImportStore(IMemoryCache cache)
{
    private sealed record Preview(string Id, IReadOnlyList<StudentImportInput> Rows);
    private readonly object gate = new();
    private static string Key(int actor) => $"StudentImport:{actor}";

    public string Save(int actor, IReadOnlyList<StudentImportInput> rows)
    {
        lock (gate)
        {
            var id = Guid.NewGuid().ToString("N");
            cache.Set(Key(actor), new Preview(id, rows), TimeSpan.FromMinutes(15));
            return id;
        }
    }

    public IReadOnlyList<StudentImportInput>? Take(int actor, string? id)
    {
        lock (gate)
        {
            if (id is null || !cache.TryGetValue<Preview>(Key(actor), out var preview) || preview?.Id != id) return null;
            cache.Remove(Key(actor));
            return preview.Rows;
        }
    }
}
