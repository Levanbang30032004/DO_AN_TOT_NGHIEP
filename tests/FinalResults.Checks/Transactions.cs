using DoAnTotNghiep.Features.Notifications.Hubs;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task FailureSafety(TestApp app, Checks c, Fixture f)
    {
        var preview=await Preview(app,f);var before=await PublicationFingerprint(app);
        await app.ReadAsync(async db=>{await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_result_notice BEFORE INSERT ON Notifications WHEN NEW.Title='Kết quả đánh giá đã được công bố' BEGIN SELECT RAISE(ABORT,'isolated notification failure'); END;");return 0;});
        try {await Publish(app,f,preview.Token);c.That(false,"Injected publication notice must fail");}
        catch(DbUpdateException) {c.That(true,"Publication aborts on persisted-notification failure");}
        c.That(await PublicationFingerprint(app)==before && await Hidden(app,f),"Notice failure rolls back final score, audit receipt and notification together");
        await app.ReadAsync(async db=>{await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_result_notice;");return 0;});
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var service=scope.ServiceProvider.GetRequiredService<FinalResultService>();
        var hub=new ResultHub();var dispatcher=new NotificationRealtimeDispatcher(hub,NullLogger<NotificationRealtimeDispatcher>.Instance);
        await service.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token);
        c.That(hub.Deliveries.Count==0,"FinalResultService emits no SignalR signal before post-commit dispatch");
        var notices=await db.Notifications.AsNoTracking().Where(n=>n.Title=="Kết quả đánh giá đã được công bố").OrderByDescending(n=>n.NotificationId).Take(1).ToArrayAsync();
        c.That(notices.Length==1 && notices[0].RecipientUserId==f.Student && notices[0].TargetUrl=="/Student/Results","Committed publication notification addresses exactly the result owner");
        await dispatcher.FlushCommittedAsync(db);
        c.That(hub.Deliveries.Count==1 && hub.Deliveries[0].SequenceEqual(new[] {f.Student.ToString()}),"Post-commit dispatch addresses exactly that student");
        await dispatcher.FlushCommittedAsync(db);c.That(hub.Deliveries.Count==1,"Repeated flush does not send duplicate result signals");
        var active=await Preview(app,f);before=await PublicationFingerprint(app);
        await app.ReadAsync(async data=>{await data.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_withdrawal BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Result.Withdrawn.v1' BEGIN SELECT RAISE(ABORT,'isolated withdrawal failure'); END;");return 0;});
        try {await Withdraw(app,f);c.That(false,"Injected withdrawal audit must fail");}
        catch(DbUpdateException) {c.That(true,"Withdrawal aborts on receipt failure");}
        c.That(await PublicationFingerprint(app)==before && !await Hidden(app,f),"Failed withdrawal preserves previous visible result and creates no notice");
        await app.ReadAsync(async data=>{await data.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_withdrawal;");return 0;});
        await service.WithdrawAsync(f.Admin,"Internship",f.Placement,new() {Version=active.Result.Version,Reason="Transport failure test"});
        hub.Fail=true;await dispatcher.FlushCommittedAsync(db);
        c.That(await Hidden(app,f) && await db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Student && n.Title=="Công bố kết quả đã được thu hồi"),"SignalR outage cannot reverse withdrawal or lose its inbox notice");
        preview=await Preview(app,f);await service.PublishAsync(f.Admin,"Internship",f.Placement,preview.Token);await dispatcher.FlushCommittedAsync(db);
        c.That(!await Hidden(app,f) && await db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Student && n.Title=="Kết quả đánh giá đã được công bố"),"SignalR outage cannot reverse committed publication");
    }

    private sealed class ResultHub : IHubContext<NotificationHub>
    {
        public bool Fail {get;set;}
        public List<string[]> Deliveries {get;}=[];
        public IHubClients Clients=>new ResultClients(this);
        public IGroupManager Groups=>throw new NotSupportedException();
        private sealed class Proxy(ResultHub owner,string[] ids):IClientProxy
        {
            public Task SendCoreAsync(string method,object?[] args,CancellationToken cancellationToken=default)
            {
                if(owner.Fail)throw new IOException("Synthetic SignalR outage");
                if(method!="NotificationsChanged" || args.Length!=0)throw new InvalidOperationException("Private result payload in realtime signal");
                owner.Deliveries.Add(ids);return Task.CompletedTask;
            }
        }
        private sealed class ResultClients(ResultHub owner):IHubClients
        {
            public IClientProxy Users(IReadOnlyList<string> ids)=>new Proxy(owner,ids.ToArray());
            public IClientProxy User(string id)=>Users([id]);
            public IClientProxy All=>throw new NotSupportedException();
            public IClientProxy AllExcept(IReadOnlyList<string> ids)=>throw new NotSupportedException();
            public IClientProxy Client(string id)=>throw new NotSupportedException();
            public IClientProxy Clients(IReadOnlyList<string> ids)=>throw new NotSupportedException();
            public IClientProxy Group(string name)=>throw new NotSupportedException();
            public IClientProxy Groups(IReadOnlyList<string> names)=>throw new NotSupportedException();
            public IClientProxy GroupExcept(string name,IReadOnlyList<string> ids)=>throw new NotSupportedException();
        }
    }
}
