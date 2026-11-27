using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using System.Runtime.CompilerServices;

namespace DoAnTotNghiep.Features.Notifications.Services;

// Call only inside the existing business transaction, after transition/version checks.
// The caller commits business data and notifications together; no backfill or external delivery.
internal static class NotificationWriter
{
    private sealed class Pending
    {
        public List<Notification> Added { get; } = [];
        public HashSet<int> Changed { get; } = [];
    }
    private static readonly ConditionalWeakTable<DoAnDbContext, Pending> Changes = new();
    public static void Add(DoAnDbContext db, DateTime now, IEnumerable<int> recipients, string title, string message, string url)
    {
        foreach (var recipient in recipients.Distinct())
        {
            var notification = new Notification { RecipientUserId = recipient, Title = title, Message = message,
                TargetUrl = string.IsNullOrEmpty(url) ? null : url, CreatedAt = now, IsRead = false };
            db.Notifications.Add(notification); Changes.GetOrCreateValue(db).Added.Add(notification);
        }
    }
    public static void Changed(DoAnDbContext db, int userId) => Changes.GetOrCreateValue(db).Changed.Add(userId);
    // This is only a post-commit delivery hint. The authoritative inbox is always in SQL.
    public static (Notification[] Added, int[] Changed) Drain(DoAnDbContext db)
    {
        if (!Changes.TryGetValue(db, out var pending)) return ([], []);
        Changes.Remove(db); return (pending.Added.ToArray(), pending.Changed.ToArray());
    }
}
