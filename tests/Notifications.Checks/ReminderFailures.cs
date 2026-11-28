using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static async Task ReminderFailures(Checks c)
    {
        using var app=new TestApp(); app.UseAcceptedInternshipEnrollments = true;
        app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"]="2.5";
        app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"]="90";
        await app.SeedAsync(); var f=await Fixtures(app); var now=app.Clock.GetUtcNow().UtcDateTime;
        var round=await app.ReadAsync(async db=> {
            var r=(await db.InternshipRounds.FindAsync(f.InternshipRound))!;r.Status="Open";r.RegistrationStart=now.AddDays(-1);r.RegistrationEnd=now.AddDays(7).AddMinutes(5);
            (await db.InternshipPositions.SingleAsync()).Deadline=now.AddDays(20);
            await db.SaveChangesAsync();return r.InternshipRoundId;
        });
        await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        var baseline=await Count(app);
        app.Clock.Advance(TimeSpan.FromMinutes(10));
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_reminder BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Notification.DeadlineReminder' BEGIN SELECT RAISE(ABORT,'memory reminder receipt failure'); END;"); return 0; });
        try { await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync()); c.That(false,"Reminder receipt failure must fail scan"); }
        catch(DbUpdateException) { c.That(true,"Reminder receipt failure aborts scan transaction"); }
        c.That(await Count(app)==baseline && await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Cursor))==1,
            "Failed reminder scan rolls back notifications, receipts and checkpoint together");
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_reminder;"); return 0; });
        c.That(await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync())>0, "New scope retries failed reminder window exactly once");
        var originalReceipts=await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Reminder && l.DetailDescription!.Contains("reminder:v1:internship-")));
        await app.ReadAsync(async db=> { (await db.InternshipRounds.FindAsync(round))!.RegistrationEnd=now.AddDays(20); await db.SaveChangesAsync(); return 0; });
        app.Clock.Advance(TimeSpan.FromDays(4));
        await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
        c.That(await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Reminder && l.DetailDescription!.Contains("reminder:v1:internship-")))==originalReceipts,
            "Changed deadline never triggers the old three-day reminder");
        // Simulate a long outage: the 3-day point is 2 hours old, outside the 15-minute recovery window.
        await app.ReadAsync(async db=> { (await db.InternshipRounds.FindAsync(round))!.RegistrationEnd=app.Clock.GetUtcNow().UtcDateTime.AddDays(3).AddHours(1); await db.SaveChangesAsync(); return 0; });
        app.Clock.Advance(TimeSpan.FromHours(3));
        c.That(await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync())==0, "Long-outage restart suppresses historical reminder backlog");
        app.Clock.Advance(TimeSpan.FromHours(-1));
        var cursorCount=await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Cursor));
        c.That(await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync())==0 && await app.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Cursor))==cursorCount,
            "Backward clock movement does not rewind the persisted cursor");

        using var workerApp=new TestApp(); await workerApp.SeedAsync();
        using (var disabled=new DeadlineReminderWorker(workerApp.Services.GetRequiredService<IServiceScopeFactory>(),workerApp.Clock,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Notifications:Reminders:Enabled"]="false" }).Build(),NullLogger<DeadlineReminderWorker>.Instance)) {
            await disabled.StartAsync(CancellationToken.None);await disabled.StopAsync(CancellationToken.None);
        }
        c.That(!await workerApp.ReadAsync(db=>db.AuditLogs.AnyAsync(l=>l.ActionType==NotificationEventTypes.Cursor)), "Explicit false configuration prevents background worker writes");
        using (var enabled=new DeadlineReminderWorker(workerApp.Services.GetRequiredService<IServiceScopeFactory>(),workerApp.Clock,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Notifications:Reminders:Enabled"]="true" }).Build(),NullLogger<DeadlineReminderWorker>.Instance)) {
            await enabled.StartAsync(CancellationToken.None);
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while(!await workerApp.ReadAsync(db=>db.AuditLogs.AnyAsync(l=>l.ActionType==NotificationEventTypes.Cursor))) await Task.Delay(25,timeout.Token);
            await enabled.StopAsync(CancellationToken.None);
        }
        c.That(await workerApp.ReadAsync(db=>db.AuditLogs.CountAsync(l=>l.ActionType==NotificationEventTypes.Cursor))==1 && await Count(workerApp)==0,
            "Opt-in worker starts with a durable checkpoint and stops cleanly without startup backfill");
    }
}
