using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Shared.Services;

internal static class ManagementSupport
{
    public static string Version(object value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value))));
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public static void Log(DoAnDbContext db, int actor, string action, string entity, int id, string? detail = null) =>
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionType = action, EntityName = entity,
            EntityId = id.ToString(), DetailDescription = detail, CreatedAt = DateTime.UtcNow });

    // Các thao tác quản trị tài khoản/danh mục chia sẻ khóa transaction để chống mất cập nhật
    // và bảo vệ Admin cuối cùng. Việc duyệt đăng ký vẫn giữ khóa theo tài khoản đích.
    public static async Task LockAsync(DoAnDbContext db)
    {
        // Dùng bản ghi role Admin làm điểm khóa chung; không sửa dữ liệu của role.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT RoleId FROM dbo.Roles WITH (UPDLOCK, HOLDLOCK) WHERE RoleCode={AppRoles.Admin}");
    }
    public static Task<bool> IsAdminAsync(DoAnDbContext db, int id) => db.Users.AnyAsync(u => u.UserId == id && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Admin));
    public static string DatabaseError(Exception ex) => ex switch {
        DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } => "Email, mã hoặc danh mục này đã tồn tại. Kiểm tra lại dữ liệu.",
        DbUpdateException { InnerException: SqlException { Number: 547 } } => "Dữ liệu đang được sử dụng hoặc liên kết đã thay đổi. Không thể thực hiện thao tác này.",
        _ => "Chưa lưu được thay đổi. Hãy tải lại trang và thử lại."
    };
}
