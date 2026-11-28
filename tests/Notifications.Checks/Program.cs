using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Notifications.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using System.Globalization;
using System.Net;
using System.Text.Json;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace ReportingChecks;

internal sealed record Fixture(int Admin,int Student,int Member,int Teacher,int Employer,int Department,int OtherDepartment,int InternshipRound,int ThesisRound,int ReviewRound,int Group,int InviteGroup,int MatchingGroup,int PendingTopic,int RejectedTopic,int Application,int Placement,int Submission,int OwnNotice,int ForeignNotice,int PendingCompany,int RejectedCompany);
internal static partial class Entry
{
    public static async Task Main(string[] args)
    {
        Checks? c=null;
        try {
            if(args.Length>0 && !args.SequenceEqual(new[] {"--browser-host"})) throw new InvalidOperationException("Only SQLite RAM/TestServer supported.");
            CultureInfo.DefaultThreadCurrentCulture=CultureInfo.GetCultureInfo("vi-VN");
            using var app=new TestApp(); app.UseAcceptedInternshipEnrollments = true; app.UseAcceptedThesisEnrollments = true;
            app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.Combine(app.TempRoot,"thesis");
            app.AdditionalConfiguration["Internship:FileDirectory"]=Path.Combine(app.TempRoot,"internship");
            app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumGpa"]="2.5";app.AdditionalConfiguration["Internship:Eligibility:Default:MinimumCredits"]="90";
            app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumGpa"]="2.5";app.AdditionalConfiguration["Thesis:Eligibility:Default:MinimumCredits"]="90";
            await app.ReadAsync(db=>db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite"?Task.FromResult(0):throw new InvalidOperationException("SQLite RAM required."));
            await app.SeedAsync();var f=await Fixtures(app);c=new Checks(app);
            if(args.Length>0) {
                await app.ReadAsync(async db=> { var round=(await db.InternshipRounds.FindAsync(f.InternshipRound))!;round.Status="Open";round.RegistrationStart=app.Clock.GetUtcNow().UtcDateTime.AddDays(-1);round.RegistrationEnd=app.Clock.GetUtcNow().UtcDateTime.AddDays(10);await db.SaveChangesAsync();return 0; });
                await BrowserHost.Run(app);return;
            }
            await Inbox(app,c,f);await Broadcasts(app,c,f);await Business(app,c,f);await MoreEvents(app,c,f);
            await Reliability(app,c,f);await Sessions(c);await LargeBroadcast(c);await Reminders(c);await ReminderFailures(c);
            Console.WriteLine($"Passed: {c.Passed}, Failed: 0, Skipped: 0");
            Console.WriteLine("SQLite RAM/TestServer only. No main SQL, K63, schema, passwords, grades, migrations or production notifications changed.");
        } catch(Exception e) { Console.Error.WriteLine($"Passed: {c?.Passed??0}, Failed: 1, Skipped: 0\n{e}");Environment.ExitCode=1; }
    }
    private static async Task<T> Use<TService,T>(TestApp app,Func<TService,Task<T>> action) where TService:notnull
    { using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<TService>()); }
    private static Task<int> Count(TestApp app) => app.ReadAsync(db=>db.Notifications.CountAsync());
    private static async Task Inbox(TestApp app,Checks c,Fixture f)
    {
        using var student=await c.Login("student");using var other=await c.Login("student2");using var guest=app.Client();
        c.That(Checks.Denied(await guest.GetAsync("/Notifications/Summary")),"Anonymous summary denied");
        var summary=await student.GetAsync("/Notifications/Summary?RecipientUserId="+f.Member);var json=await summary.Content.ReadAsStringAsync();
        c.That(summary.IsSuccessStatusCode && !json.Contains("FOREIGN PRIVATE NOTICE"),"Summary always uses cookie recipient");
        using(var document=JsonDocument.Parse(json)) c.That(document.RootElement.GetProperty("unread").GetInt32()==26 && document.RootElement.GetProperty("latest").GetArrayLength()==6,"Summary returns unread count and only six latest records");
        c.That((await student.PostAsync("/Notifications/ReadAll",Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Read all requires CSRF");
        c.That((await student.PostAsync("/Notifications/Unread/"+f.OwnNotice,Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Mark unread requires CSRF");
        c.That(Checks.Redirect(await Checks.Post(student,"/Notifications","/Notifications/ReadAll",new())),"Read all completes for own inbox");
        c.That(await Use<NotificationService,int>(app,s=>s.UnreadAsync(f.Student))==0,"Read all clears only current recipient unread count");
        c.That((await Use<NotificationService,NotificationPage>(app,s=>s.ListAsync(f.Student,[AppRoles.Student],1,true))).Rows.Count==0,"Read all leaves an empty unread list");
        c.That(await app.ReadAsync(db=>db.Notifications.Where(n=>n.NotificationId==f.ForeignNotice).AllAsync(n=>!n.IsRead)),"Read all preserves other account inbox");
        c.That(Checks.Redirect(await Checks.Post(student,"/Notifications","/Notifications/Unread/"+f.OwnNotice,new())),"Recipient can mark own notice unread");
        c.That(await Use<NotificationService,int>(app,s=>s.UnreadAsync(f.Student))==1,"Unread count increases exactly once");
        c.That((await Checks.Post(other,"/Notifications","/Notifications/Unread/"+f.OwnNotice,new())).StatusCode==HttpStatusCode.NotFound,"Other account cannot mark unread");
        c.That((await guest.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1",Checks.Form())).StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Unauthorized,"SignalR negotiate requires cookie authentication");
        c.That((await student.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1",Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"SignalR negotiate enforces CSRF");
        var csrf=Checks.Token(await student.GetStringAsync("/Notifications"));
        using(var request=new HttpRequestMessage(HttpMethod.Post,"/hubs/notifications/negotiate?negotiateVersion=1")) {
            request.Headers.Add("RequestVerificationToken",csrf);request.Headers.Add("Origin","https://evil.invalid");
            c.That((await student.SendAsync(request)).StatusCode==HttpStatusCode.Forbidden,"Cross-origin SignalR is rejected");
        }
        using(var request=new HttpRequestMessage(HttpMethod.Post,"/hubs/notifications/negotiate?negotiateVersion=1")) {
            request.Headers.Add("RequestVerificationToken",csrf);var response=await student.SendAsync(request);
            c.That(response.IsSuccessStatusCode && (await response.Content.ReadAsStringAsync()).Contains("connectionToken"),"Authorized SignalR negotiation works");
        }
    }
    private static async Task Broadcasts(TestApp app,Checks c,Fixture f)
    {
        await app.ReadAsync(async db=> {
            var role=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Lecturer);
            db.UserRoles.Add(new() {UserId=f.Member,Role=role,AssignedAt=app.Clock.GetUtcNow().UtcDateTime});
            db.Lecturers.Add(new() {LecturerId=f.Member,LecturerCode="MULTI",DepartmentId=f.Department,MaxInternshipQuota=5,MaxThesisQuota=5});
            await db.SaveChangesAsync();return 0;
        });
        using var admin=await c.Login("admin");using var student=await c.Login("student");using var teacher=await c.Login("lecturer");using var employer=await c.Login("employer");using var guest=app.Client();
        foreach(var client in new[] {student,teacher,employer,guest}) foreach(var path in new[] {"/Admin/Notifications","/Admin/Notifications/Create"}) c.That(Checks.Denied(await client.GetAsync(path)),"Broadcast administration enforces Admin role");
        c.That((await admin.PostAsync("/Admin/Notifications/Preview",Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Broadcast preview requires CSRF");
        c.That((await admin.PostAsync("/Admin/Notifications/Send",Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Broadcast send requires CSRF");
        var original=await Count(app);
        foreach(var audience in new[] {"All",AppRoles.Student,AppRoles.Lecturer,AppRoles.Employer,AppRoles.Admin}) {
            var ids=await Use<NotificationRecipientResolver,int[]>(app,s=>s.RoleAsync(audience));
            var title="General fixture "+audience;
            var preview=await Checks.Post(admin,"/Admin/Notifications/Create","/Admin/Notifications/Preview",new() { ["Title"]=title,["Message"]="<script>never execute</script>",["Audience"]=audience,["Url"]="/Home/Guide" });
            var html=await preview.Content.ReadAsStringAsync();
            c.That(preview.IsSuccessStatusCode && Checks.Decode(html).Contains(ids.Length+" tài khoản dự kiến"),"Preview shows exact unique active recipient count: "+audience);
            c.That(await Count(app)==original,"Preview does not persist notifications: "+audience);
            c.That(html.Contains("&lt;script&gt;") && !html.Contains("<script>never execute"),"Broadcast preview safely encodes text");
            var token=Checks.Field(html,"Token");var data=new Dictionary<string,string> { ["Token"]=token,["__RequestVerificationToken"]=Checks.Token(html) };
            var results=await Task.WhenAll(admin.PostAsync("/Admin/Notifications/Send",Checks.Form(data)),admin.PostAsync("/Admin/Notifications/Send",Checks.Form(data)));
            c.That(results.All(Checks.Redirect),"Concurrent double-send returns a persisted receipt: "+audience);
            var actual=await app.ReadAsync(db=>db.Notifications.Where(n=>n.Title==title).Select(n=>n.RecipientUserId).ToArrayAsync());
            c.That(actual.Length==ids.Length && actual.Order().SequenceEqual(ids.Order()),"Broadcast goes once to each active appropriate account: "+audience);
            c.That(Checks.Redirect(await admin.PostAsync("/Admin/Notifications/Send",Checks.Form(data))),"Old confirmation form is idempotent");
            c.That(await Count(app)==original+ids.Length,"Repeated confirmation creates no extra rows");original+=ids.Length;
        }
        foreach(var (audience,url) in new[] {("All","/Student/Internships"),("Student","https://evil.invalid"),("All","/Student/Internships/Placement/1"),("Student","/Lecturer/Thesis"),("All","//evil.invalid")}) {
            var response=await Checks.Post(admin,"/Admin/Notifications/Create","/Admin/Notifications/Preview",new() { ["Title"]="Bad URL",["Message"]="Fixture",["Audience"]=audience,["Url"]=url });
            c.That((int)response.StatusCode==422,"Broadcast rejects private, wrong-role and external destinations");
        }
        foreach(var title in new[] {"GPA: 3.8", "password=fixture", "điểm chưa công bố: 9"}) {
            var response=await Checks.Post(admin,"/Admin/Notifications/Create","/Admin/Notifications/Preview",new() { ["Title"]=title,["Message"]="Memory content",["Audience"]="All" });
            c.That((int)response.StatusCode==422,"Broadcast refuses sensitive labelled data in title before preview");
        }
        var prepared=await Use<NotificationBroadcastService,NotificationBroadcastPreview>(app,s=>s.PreviewAsync(f.Admin,new() {Title="Stale set",Message="Fixture",Audience=AppRoles.Student}));
        await app.ReadAsync(async db=> { (await db.Users.FindAsync(f.Member))!.IsActive=false;await db.SaveChangesAsync();return 0; });
        try { await Use<NotificationBroadcastService,NotificationBroadcastResult>(app,s=>s.SendAsync(f.Admin,prepared.Token));c.That(false,"Stale audience must fail"); }
        catch(GradingRuleException e) { c.That(e.Status==409,"Changed audience invalidates preview"); }
        await app.ReadAsync(async db=> { (await db.Users.FindAsync(f.Member))!.IsActive=true;await db.SaveChangesAsync();return 0; });
        var fail=await Use<NotificationBroadcastService,NotificationBroadcastPreview>(app,s=>s.PreviewAsync(f.Admin,new() {Title="Rollback broadcast",Message="Fixture",Audience="All"}));
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_broadcast_receipt BEFORE INSERT ON AuditLogs WHEN NEW.ActionType='Notification.BroadcastSent' BEGIN SELECT RAISE(ABORT,'fixture failure'); END;");return 0; });
        try { await Use<NotificationBroadcastService,NotificationBroadcastResult>(app,s=>s.SendAsync(f.Admin,fail.Token));c.That(false,"Broadcast audit failure must reject"); } catch(DbUpdateException) { c.That(true,"Receipt failure aborts broadcast"); }
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Rollback broadcast")),"No notifications survive uncommitted batch");
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_broadcast_receipt;");return 0; });
        c.That(!(await Use<NotificationBroadcastService,NotificationBroadcastResult>(app,s=>s.SendAsync(f.Admin,fail.Token))).AlreadySent,"Failed batch can be retried after rollback");
        var history=await Use<NotificationBroadcastService,NotificationBroadcastPage>(app,s=>s.HistoryAsync(f.Admin,1));
        c.That(history.Total==6 && history.Rows.All(r=>r.Verified),"History contains only six actual committed broadcasts");
        c.That((await admin.GetAsync("/Admin/Notifications")).IsSuccessStatusCode,"Broadcast history renders without invented legacy rows");
    }
}
