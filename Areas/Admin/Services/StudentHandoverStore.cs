using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnTotNghiep.Areas.Admin.Services;

// Kho riêng, có giới hạn dung lượng; không lưu file rõ, cookie hoặc mật khẩu trong DB.
// File chỉ tồn tại 15 phút và mất khi ứng dụng khởi động lại.
public sealed class StudentHandoverStore(IDataProtectionProvider protection, TimeProvider clock) : IDisposable
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);
    private readonly IDataProtector protector = protection.CreateProtector("DoAnTotNghiep.StudentHandover.v1");
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 64 * 1024 * 1024 });
    private readonly object gate = new();
    private sealed record Entry(int Owner, byte[] ProtectedFile, DateTimeOffset ExpiresAt);

    public string Save(int owner, byte[] excel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(owner);
        if (excel.Length is 0 or > 16 * 1024 * 1024) throw new InvalidOperationException("File bàn giao vượt giới hạn cho phép.");
        var encrypted = protector.Protect(excel);
        var id = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        lock (gate)
        {
            cache.Set(id, new Entry(owner, encrypted, clock.GetUtcNow() + Lifetime),
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = Lifetime, Size = encrypted.Length });
            if (!cache.TryGetValue(id, out Entry? _))
                throw new InvalidOperationException("Kho bàn giao đang đầy. Hãy tải các file đang chờ trước khi cấp thêm tài khoản.");
        }
        return id;
    }

    public byte[]? Take(int owner, string? id)
    {
        if (id is null || id.Length != 43) return null;
        Entry? entry;
        lock (gate)
        {
            if (!cache.TryGetValue(id, out entry) || entry is null || entry.Owner != owner) return null;
            // Lấy ra trước khi giải mã/trả HTTP: hai lần tải đồng thời không cùng thành công.
            cache.Remove(id);
            if (entry.ExpiresAt <= clock.GetUtcNow()) return null;
        }
        try { return protector.Unprotect(entry.ProtectedFile); }
        catch (CryptographicException) { return null; }
    }

    public void Discard(int owner, string? id)
    {
        if (id is null) return;
        lock (gate)
        {
            if (cache.TryGetValue(id, out Entry? entry) && entry?.Owner == owner) cache.Remove(id);
        }
    }

    public void Dispose() => cache.Dispose();
}
