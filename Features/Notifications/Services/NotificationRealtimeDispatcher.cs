using DoAnTotNghiep.Features.Notifications.Hubs;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

public sealed class NotificationRealtimeDispatcher(IHubContext<NotificationHub> hub, ILogger<NotificationRealtimeDispatcher> logger)
{
    public async Task ChangedAsync(IEnumerable<int> recipients, CancellationToken cancellation = default)
    {
        try {
            foreach (var batch in recipients.Distinct().Chunk(500))
                await hub.Clients.Users(batch.Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray())
                    .SendAsync("NotificationsChanged", cancellation);
        }
        catch (Exception e) when (e is not OutOfMemoryException) {
            // Delivery failure must never undo a committed business transaction or expose notification content in logs.
            logger.LogWarning("Notification realtime delivery unavailable ({ErrorType}); inbox remains persisted.", e.GetType().Name);
        }
    }
    public async Task FlushCommittedAsync(DoAnDbContext db, CancellationToken cancellation = default)
    {
        try {
        if (db.Database.CurrentTransaction is not null) return;
        var pending = NotificationWriter.Drain(db);
        var ids = pending.Added.Where(n => n.NotificationId > 0).Select(n => n.NotificationId).Distinct().ToArray();
        var persisted = new HashSet<int>(pending.Changed);
        // A large broadcast must not turn the post-commit check into one SQL IN with thousands of parameters.
        foreach (var batch in ids.Chunk(500))
            persisted.UnionWith(await db.Notifications.AsNoTracking().Where(n => batch.Contains(n.NotificationId))
                .Select(n => n.RecipientUserId).Distinct().ToArrayAsync(cancellation));
        await ChangedAsync(persisted, cancellation);
        } catch(Exception e) when(e is not OutOfMemoryException) {
            logger.LogWarning("Notification realtime reconciliation unavailable ({ErrorType}); inbox remains persisted.",e.GetType().Name);
        }
    }
}

// All existing HTTP business services finish/dispose their transactions before returning an action result.
// Direct/background callers explicitly flush after committing. No SignalR signal is sent from SaveChanges.
public sealed class NotificationCommitFilter(DoAnDbContext db, NotificationRealtimeDispatcher realtime) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var result = await next();
        if (result.Exception is null || result.ExceptionHandled) await realtime.FlushCommittedAsync(db);
    }
}
