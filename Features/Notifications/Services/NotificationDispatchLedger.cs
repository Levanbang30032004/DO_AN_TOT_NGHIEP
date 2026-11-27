using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

// Existing AuditLogs hold versioned dispatch receipts, protected by the existing database transaction lock.
// This is not a SignalR outbox. Never delete these receipts while their idempotency keys remain valid.
internal static class NotificationDispatchLedger
{
    public static string Hash(string key) => WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    public static string RecipientHash(IEnumerable<int> ids) => Hash(string.Join(",",ids.Distinct().Order()));
    public static Task<bool> ExistsAsync(DoAnDbContext db, string key) {
        var hash=Hash(key); return db.AuditLogs.AnyAsync(l=>l.EntityName==NotificationEventTypes.LedgerEntity && l.EntityId==hash);
    }
    public static void Record(DoAnDbContext db, string key, string action, int? actor, DateTime now, object details) => db.AuditLogs.Add(new AuditLog {
        EntityName=NotificationEventTypes.LedgerEntity, EntityId=Hash(key), ActionType=action,ActorUserId=actor,CreatedAt=now,
        DetailDescription=JsonSerializer.Serialize(details)
    });
}
