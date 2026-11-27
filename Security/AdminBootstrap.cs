using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using System.Text;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Security;

public static class AdminBootstrap
{
    public static async Task RunAsync(IServiceProvider services, TextReader? input = null)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        if (await db.UserRoles.AnyAsync(r => r.Role.RoleCode == AppRoles.Admin))
        {
            Console.WriteLine("Đã có tài khoản mang vai trò Admin. Lệnh này chỉ dùng cấp Admin đầu tiên, không mở lại Admin đang bị khóa.");
            return;
        }
        Console.Write("Email Admin: ");
        var reader = input ?? Console.In;
        var email = reader.ReadLine()?.Trim() ?? "";
        Console.Write("Họ và tên: ");
        var name = reader.ReadLine()?.Trim() ?? "";
        Console.Write("Mật khẩu (10–128 ký tự, không hiển thị): ");
        var password = ReadPassword(input);
        Console.Write("Nhập lại mật khẩu: ");
        var confirmation = ReadPassword(input);
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) ||
            email.Length > 150 || string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            password.Length is < 10 or > 128 || password != confirmation)
        {
            Console.WriteLine("Thông tin chưa hợp lệ hoặc hai mật khẩu chưa trùng nhau. Chưa tạo tài khoản.");
            return;
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);
        if (await db.UserRoles.AnyAsync(r => r.Role.RoleCode == AppRoles.Admin)) { Console.WriteLine("Đã có Admin được cấp trước. Không tạo thêm."); return; }
        if (await db.Users.AnyAsync(u => u.Email == email)) { Console.WriteLine("Email đã có tài khoản. Không thay đổi tài khoản hoặc vai trò hiện có."); return; }
        var role = await db.Roles.SingleOrDefaultAsync(r => r.RoleCode == AppRoles.Admin);
        if (role is null) { Console.WriteLine("Database chưa có role Admin. Hãy kiểm tra danh mục Roles."); return; }
        var user = new User { Email = email, FullName = name, IsActive = true, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>().HashPassword(user, password);
        user.UserRoles.Add(new UserRole { RoleId = role.RoleId, AssignedAt = DateTime.UtcNow });
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine("Đã tạo Admin đầu tiên. Bạn có thể chạy website và đăng nhập bằng tài khoản vừa đặt.");
    }

    private static string ReadPassword(TextReader? input)
    {
        if (input is not null || Console.IsInputRedirected) return (input ?? Console.In).ReadLine() ?? "";
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
            if (key.Key == ConsoleKey.Backspace && value.Length > 0) value.Length--;
            else if (!char.IsControl(key.KeyChar) && value.Length < 129) value.Append(key.KeyChar);
        }
    }
}
