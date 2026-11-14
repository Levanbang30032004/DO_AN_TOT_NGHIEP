using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Services;

public sealed class PasswordRecoveryService
{
    private readonly ITimeLimitedDataProtector _protector;
    private readonly DoAnDbContext _db;
    private readonly AccountService _accounts;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private sealed record ResetPayload(int UserId, string PasswordVersion);

    public PasswordRecoveryService(IDataProtectionProvider protection, DoAnDbContext db,
        AccountService accounts, IWebHostEnvironment environment, IConfiguration configuration)
    {
        _protector = protection.CreateProtector("DoAnTotNghiep.PasswordReset.v1").ToTimeLimitedDataProtector();
        _db = db; _accounts = accounts; _environment = environment; _configuration = configuration;
    }

    public bool DeliveryAvailable => _environment.IsDevelopment();

    public async Task SendDevelopmentEmailAsync(User user)
    {
        if (!DeliveryAvailable) throw new InvalidOperationException("Chưa cấu hình dịch vụ email.");
        var publicUrl = _configuration["Account:PublicBaseUrl"] ?? "http://localhost:5107";
        if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != "http" && baseUri.Scheme != "https") || !string.IsNullOrEmpty(baseUri.UserInfo))
            throw new InvalidOperationException("Account:PublicBaseUrl chưa hợp lệ.");

        var payload = JsonSerializer.SerializeToUtf8Bytes(new ResetPayload(user.UserId, AccountClaims.Version(user.PasswordHash)));
        var token = WebEncoders.Base64UrlEncode(_protector.Protect(payload, DateTimeOffset.UtcNow.AddMinutes(30)));
        // Dùng URL từ cấu hình, không tin Host header do người gửi yêu cầu cung cấp.
        var link = QueryHelpers.AddQueryString(new Uri(baseUri, "/Account/ResetPassword").AbsoluteUri, "token", token);
        var encoder = HtmlEncoder.Default;
        var html = $"<!doctype html><html lang=\"vi\"><meta charset=\"utf-8\"><title>Đặt lại mật khẩu</title>" +
            $"<body><h1>Đặt lại mật khẩu</h1><p>Gửi đến: {encoder.Encode(user.Email)}</p>" +
            $"<p>Liên kết có hiệu lực 30 phút và chỉ sử dụng được một lần.</p><p><a href=\"{encoder.Encode(link)}\">Đặt mật khẩu mới</a></p>" +
            "<p>Nếu bạn không yêu cầu, hãy bỏ qua thư này.</p></body></html>";
        var folder = _configuration["Account:DevMailDirectory"] ?? Path.Combine(_environment.ContentRootPath, "App_Data", "DevMail");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}.html"), html);
    }

    public async Task<User?> ValidateAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096) return null;
        try
        {
            var bytes = _protector.Unprotect(WebEncoders.Base64UrlDecode(token), out _);
            var payload = JsonSerializer.Deserialize<ResetPayload>(bytes);
            if (payload is null) return null;
            var user = await _db.Users.SingleOrDefaultAsync(u => u.UserId == payload.UserId && u.IsActive);
            return user is not null && AccountClaims.Version(user.PasswordHash) == payload.PasswordVersion ? user : null;
        }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
        catch (JsonException) { return null; }
    }

    public async Task<bool> ResetAsync(string token, string password)
    {
        var user = await ValidateAsync(token);
        return user is not null && await _accounts.ReplacePasswordAsync(user, password);
    }
}
