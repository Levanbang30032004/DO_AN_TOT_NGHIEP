using DoAnTotNghiep.Features.Notifications.Hubs;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Features.Account.Services;
using System.Security.Claims;
using System.Net.WebSockets;
using System.Text;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static async Task Reliability(TestApp app, Checks c, Fixture f)
    {
        var hub = new RecordingHub();
        var dispatcher = new NotificationRealtimeDispatcher(hub, NullLogger<NotificationRealtimeDispatcher>.Instance);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            NotificationWriter.Add(db, app.Clock.GetUtcNow().UtcDateTime, [f.Member], "Commit fixture", "Private fixture", "/Notifications");
            await db.SaveChangesAsync();
            await dispatcher.FlushCommittedAsync(db);
            c.That(hub.Deliveries.Count == 0, "Saved but uncommitted notification emits no realtime signal");
            await tx.CommitAsync();
        }
        await dispatcher.FlushCommittedAsync(db);
        c.That(hub.Deliveries.Count == 1 && hub.Deliveries[0].Users.SequenceEqual(new[] {f.Member.ToString()}) && hub.Deliveries[0].Arguments == 0,
            "Post-commit realtime targets exact UserId without private payload");
        await dispatcher.FlushCommittedAsync(db);
        c.That(hub.Deliveries.Count == 1, "Drained commit hint is not sent twice");
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            NotificationWriter.Add(db, app.Clock.GetUtcNow().UtcDateTime, [f.Student], "Rollback fixture", "Fixture", "/Notifications");
            await db.SaveChangesAsync();
            await tx.RollbackAsync();
        }
        db.ChangeTracker.Clear();
        await dispatcher.FlushCommittedAsync(db);
        c.That(hub.Deliveries.Count == 1 && !await db.Notifications.AnyAsync(n => n.Title == "Rollback fixture"), "Rollback emits no success signal and retains no notification");
        hub.Fail = true;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            NotificationWriter.Add(db, app.Clock.GetUtcNow().UtcDateTime, [f.Member], "Transport failure fixture", "Fixture", "/Notifications");
            await db.SaveChangesAsync(); await tx.CommitAsync();
        }
        await dispatcher.FlushCommittedAsync(db);
        c.That(await db.Notifications.AnyAsync(n => n.Title == "Transport failure fixture"), "SignalR outage leaves the committed inbox intact");
        c.That((await Use<NotificationService,NotificationSummary>(app, s => s.SummaryAsync(f.Member, [AppRoles.Student]))).Latest.Any(n => n.Title == "Transport failure fixture"),
            "Offline/transport-failed notification is recoverable from authoritative summary");
    }

    private static async Task Sessions(Checks c)
    {
        using var app = new TestApp(); await app.SeedAsync();
        var checks = new Checks(app, c);
        using var client = await checks.Login("student");
        var principal = await app.ReadAsync(async db => {
            var user = await db.Users.Include(u => u.UserRoles).ThenInclude(r => r.Role).Include(u => u.Student).SingleAsync(u => u.Email == "student@example.invalid");
            return app.Services.CreateScope().UsePrincipal(user);
        });
        async Task<bool> Aborted(ClaimsPrincipal identity)
        {
            using var scope = app.Services.CreateScope();
            var context = new Caller(identity);
            var hub = new NotificationHub(scope.ServiceProvider.GetRequiredService<AccountCookieEvents>()) { Context = context };
            await hub.CheckSession(); return context.Aborted;
        }
        c.That(!await Aborted(principal), "Hub accepts current valid authenticated session");
        await SocketSession(app, c);
        var id = principal.UserId();
        await app.ReadAsync(async db => { (await db.Users.FindAsync(id))!.IsActive = false; await db.SaveChangesAsync(); return 0; });
        c.That(await Aborted(principal), "Already-connected hub aborts when account is locked");
        c.That(Checks.Denied(await client.GetAsync("/Notifications/Summary")), "Locked cookie cannot read notification summary");
        await app.ReadAsync(async db => { (await db.Users.FindAsync(id))!.IsActive = true; db.AuditLogs.Add(new() {EntityName="Users",EntityId=id.ToString(),ActionType="Account.Lock",CreatedAt=DateTime.UtcNow.AddSeconds(1)}); await db.SaveChangesAsync(); return 0; });
        c.That(await Aborted(principal), "Lock/unlock cannot revive the old hub session");
        await app.ReadAsync(async db => { await db.AuditLogs.ExecuteDeleteAsync(); (await db.Users.FindAsync(id))!.PasswordHash="Changed memory fixture"; await db.SaveChangesAsync(); return 0; });
        c.That(await Aborted(principal), "Already-connected hub aborts when password version changes");
        c.That(await Aborted(new ClaimsPrincipal(new ClaimsIdentity())), "Hub rejects missing identity/session claims");
        using var expiry = await checks.Login("lecturer");
        app.Clock.Advance(TimeSpan.FromHours(3));
        c.That(Checks.Denied(await expiry.GetAsync("/Notifications/Summary")), "Expired cookie cannot recover private notifications");
        c.That(Checks.Denied(await expiry.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", Checks.Form())), "Expired session cannot negotiate a new realtime connection");
    }

    private static async Task SocketSession(TestApp app, Checks c)
    {
        using var login=app.Client();
        var cookie=Checks.SessionCookie(await Checks.LoginInto(login,"employer"));
        var websocket=app.Server.CreateWebSocketClient();
        websocket.ConfigureRequest=request=>request.Headers["Cookie"]=cookie;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var socket=await websocket.ConnectAsync(new Uri("ws://localhost/hubs/notifications"),timeout.Token);
        await socket.SendAsync(Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e"),WebSocketMessageType.Text,true,timeout.Token);
        var buffer=new byte[4096];
        var handshake=await socket.ReceiveAsync(buffer,timeout.Token);
        c.That(handshake.MessageType==WebSocketMessageType.Text && Encoding.UTF8.GetString(buffer,0,handshake.Count).Contains("{}"), "Authenticated TestServer WebSocket completes real SignalR handshake");
        await app.ReadAsync(async db=> { (await db.Users.SingleAsync(u=>u.Email=="employer@example.invalid")).IsActive=false;await db.SaveChangesAsync();return 0;});
        await socket.SendAsync(Encoding.UTF8.GetBytes("{\"type\":1,\"invocationId\":\"1\",\"target\":\"CheckSession\",\"arguments\":[]}\u001e"),WebSocketMessageType.Text,true,timeout.Token);
        var closed=false;
        while(!closed) {
            var frame=await socket.ReceiveAsync(buffer,timeout.Token);
            closed=frame.MessageType==WebSocketMessageType.Close || Encoding.UTF8.GetString(buffer,0,frame.Count).Contains("\"type\":7");
        }
        c.That(closed,"Existing WebSocket is closed when locked account invokes session validation");
    }

    private static ClaimsPrincipal UsePrincipal(this IServiceScope scope, User user)
    {
        using (scope) return scope.ServiceProvider.GetRequiredService<AccountService>().Principal(user);
    }

    private static async Task LargeBroadcast(Checks c)
    {
        using var app = new TestApp(); await app.SeedAsync();
        var ids = await app.ReadAsync(async db => {
            var role = await db.Roles.SingleAsync(r => r.RoleCode == AppRoles.Student);
            var classId = await db.Students.Select(s => s.ClassId).FirstAsync();
            for (var i = 0; i < 2205; i++)
                db.Users.Add(new() {FullName="Memory bulk "+i,Email=$"bulk{i}@example.invalid",PasswordHash="Unused fixture",IsActive=true,CreatedAt=app.Clock.GetUtcNow().UtcDateTime,
                    Student=new() {StudentCode="BULK"+i,ClassId=classId},UserRoles=[new() {Role=role,AssignedAt=app.Clock.GetUtcNow().UtcDateTime}]});
            await db.SaveChangesAsync();
            return (Admin:await db.Users.Where(u=>u.Email=="admin@example.invalid").Select(u=>u.UserId).SingleAsync(),
                FailingUser:await db.Users.Where(u=>u.Email=="bulk1100@example.invalid").Select(u=>u.UserId).SingleAsync());
        });
        var preview = await Use<NotificationBroadcastService,NotificationBroadcastPreview>(app, s => s.PreviewAsync(ids.Admin, new() {Title="Large failure",Message="Memory batch fixture",Audience=AppRoles.Student}));
        await app.ReadAsync(async db => { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_middle_batch BEFORE INSERT ON Notifications WHEN NEW.Title='Large failure' AND NEW.RecipientUserId=(SELECT UserId FROM Users WHERE Email='bulk1100@example.invalid') BEGIN SELECT RAISE(ABORT,'memory middle batch'); END;"); return 0; });
        try { await Use<NotificationBroadcastService,NotificationBroadcastResult>(app,s=>s.SendAsync(ids.Admin,preview.Token)); c.That(false,"Middle batch must fail"); }
        catch (DbUpdateException) { c.That(true,"Large broadcast fails after preceding batches have saved inside transaction"); }
        c.That(await Count(app)==0 && !await app.ReadAsync(db=>db.AuditLogs.AnyAsync(l=>l.ActionType==NotificationEventTypes.Broadcast)), "Middle-batch failure rolls back every batch and receipt");
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_middle_batch;"); return 0; });
        using var scope=app.Services.CreateScope();
        var result=await scope.ServiceProvider.GetRequiredService<NotificationBroadcastService>().SendAsync(ids.Admin,preview.Token);
        var recorder=new RecordingHub();
        await new NotificationRealtimeDispatcher(recorder,NullLogger<NotificationRealtimeDispatcher>.Instance).FlushCommittedAsync(scope.ServiceProvider.GetRequiredService<DoAnDbContext>());
        c.That(result.Count==2207 && await Count(app)==2207, "Retry persists all 2207 unique Student recipients across five batches");
        c.That(recorder.Deliveries.Count==5 && recorder.Deliveries.All(d=>d.Users.Length<=500) && recorder.Deliveries.SelectMany(d=>d.Users).Distinct().Count()==2207,
            "Large committed broadcast reconciles and signals every recipient in bounded batches");
        c.That((await Use<NotificationBroadcastService,NotificationBroadcastResult>(app,s=>s.SendAsync(ids.Admin,preview.Token))).AlreadySent && await Count(app)==2207,
            "Large-batch receipt survives new scope and prevents repeated send");
    }

    private sealed class Caller(ClaimsPrincipal principal) : HubCallerContext
    {
        public bool Aborted { get; private set; }
        public override string ConnectionId => "fixture";
        public override string? UserIdentifier => principal.FindFirstValue(ClaimTypes.NameIdentifier);
        public override ClaimsPrincipal User => principal;
        public override IDictionary<object,object?> Items { get; } = new Dictionary<object,object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() => Aborted=true;
    }
    private sealed class RecordingHub : IHubContext<NotificationHub>
    {
        public bool Fail { get; set; }
        public List<(string[] Users,string Method,int Arguments)> Deliveries { get; } = [];
        public IHubClients Clients => new RecordingClients(this);
        public IGroupManager Groups => throw new NotSupportedException();
        private sealed class Proxy(RecordingHub owner,string[] ids) : IClientProxy
        {
            public Task SendCoreAsync(string method,object?[] args,CancellationToken cancellationToken=default)
            {
                if(owner.Fail) throw new IOException("Simulated transport outage");
                owner.Deliveries.Add((ids,method,args.Length)); return Task.CompletedTask;
            }
        }
        private sealed class RecordingClients(RecordingHub owner) : IHubClients
        {
            public IClientProxy Users(IReadOnlyList<string> userIds) => new Proxy(owner,userIds.ToArray());
            public IClientProxy User(string userId) => Users([userId]);
            public IClientProxy All => throw new NotSupportedException();
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
            public IClientProxy Client(string connectionId) => throw new NotSupportedException();
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
            public IClientProxy Group(string groupName) => throw new NotSupportedException();
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
            public IClientProxy GroupExcept(string groupName,IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        }
    }
}
