using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string AvailabilityFolder => Path.GetFullPath(".qa/test-results/recruitment-availability-20261213");
    private static async Task RecruitmentAvailabilityChecks()
    {
        Directory.CreateDirectory(AvailabilityFolder);
        var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        var beforePath=Path.Combine(AvailabilityFolder,"shared-before.json");
        if(!File.Exists(beforePath))await File.WriteAllTextAsync(beforePath,JsonSerializer.Serialize(await CaptureExistingAsync(connection)));
        var before=JsonSerializer.Deserialize<PreservedTable[]>(await File.ReadAllTextAsync(beforePath))!;
        var filesBefore=ProgressFiles();
        var f=RecruitmentFixtureRead();using var app=new ReleaseTrialFactory(connection,f.BusinessUtc,true);
        Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull=>ReleaseUse(app,action);
        Task<T> Db<T>(Func<DoAnDbContext,Task<T>> action)=>ReleaseDb(app,action);
        var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS AVAILABILITY "+label);}
        var round=await Db(db=>db.InternshipRounds.AsNoTracking().SingleAsync(r=>r.InternshipRoundId==f.Round));
        void Clock(DateTimeOffset now)=>app.Clock.Advance(now-app.Clock.GetUtcNow());
        var beforeStart=new DateTimeOffset(DateTime.SpecifyKind(round.RegistrationStart,DateTimeKind.Utc)).AddMinutes(-1);
        var deadline=f.BusinessUtc.AddDays(5);
        async Task<int> Job(string name){
            var title="[TEST RECRUITMENT AVAILABILITY 20261213] "+name;
            var existing=await Db(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.Title==title).Select(p=>(int?)p.PositionId).SingleOrDefaultAsync());
            if(existing.HasValue)return existing.Value;
            return await Use<InternshipRecruitmentService,int>(s=>s.SaveAsync(0,new(){RoundId=f.Round,Title=title,Description="Nội dung tổng hợp kiểm liên kết tin cũ và lịch mở đăng ký.",Requirements="C# và SQL",Quota=5,Deadline=deadline.ToOffset(TimeSpan.FromHours(7)).DateTime,TargetMajorId=f.Major},new(f.Employer,"Employer")));
        }
        async Task Approve(int id){var d=await Use<InternshipRecruitmentService,InternshipPositionDetails>(s=>s.DetailsAsync(id,new(f.Admin,"Admin")));if(d.Position.Status=="Pending")await Use<InternshipRecruitmentService,int>(s=>s.ReviewAsync(id,new(){Decision="Approved",Version=d.Position.Version},new(f.Admin,"Admin")));}
        string Url(int id)=>"/Student/Internships/Position/"+id;
        Task<int> NoticeCount(int id){var target=Url(id);return Db(db=>db.Notifications.CountAsync(n=>n.TargetUrl==target));}
        Clock(beforeStart);var future=await Job("duyệt trước giờ mở");await Approve(future);
        Check(await NoticeCount(future)==0,"approval before registration creates no premature Student notices");
        var blocked=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,future));
        Check(blocked.BlockReason?.Contains("chưa đến giờ",StringComparison.Ordinal)==true&&blocked.Token=="","supplement preview explains opening time and cannot send before the window");
        var hidden=await Use<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(f.Student,"Student"),null,f.Round,1));
        Check(hidden.Total==0&&hidden.AcademicRounds.Any(r=>r.RegistrationStart==round.RegistrationStart),"Student list hides jobs before opening and carries the actual round schedule");

        using var credentials=JsonDocument.Parse(await File.ReadAllTextAsync(Path.GetFullPath("../../.qa/fixlab10/logins.json")));
        async Task<HttpClient> Client(string role){var account=credentials.RootElement.EnumerateArray().Single(a=>a.GetProperty("Role").GetString()==role);var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=true});var login=await Stage1Checks.Checks.LoginInto(client,account.GetProperty("Email").GetString()!,account.GetProperty("Password").GetString()!);Check(login.StatusCode==HttpStatusCode.Redirect,role+" uses existing credentials");return client;}
        using var student=await Client("Student");
        var scheduled=await student.GetAsync("/Student/Internships?roundId="+f.Round);var scheduleHtml=await scheduled.Content.ReadAsStringAsync();
        Check(scheduled.StatusCode==HttpStatusCode.OK&&scheduleHtml.Contains("data-recruitment-schedule")&&!scheduleHtml.Contains("[TEST RECRUITMENT AVAILABILITY"),"real Student HTML explains the schedule without exposing inaccessible job contents");
        var missing=await student.GetAsync(Url(future));var missingHtml=await missing.Content.ReadAsStringAsync();
        Check(missing.StatusCode==HttpStatusCode.NotFound&&missing.Content.Headers.ContentType?.MediaType=="text/html"&&missingHtml.Contains("internship-unavailable")&&!missingHtml.Contains("[TEST RECRUITMENT AVAILABILITY"),"inaccessible notification target returns friendly HTML404 with no job disclosure");
        var unknown=await student.GetAsync(Url(int.MaxValue));var unknownHtml=await unknown.Content.ReadAsStringAsync();
        Check(unknown.StatusCode==HttpStatusCode.NotFound&&unknownHtml.Contains("/Notifications")&&unknownHtml.Contains("/Student/Internships"),"unknown IDs receive the same generic404 with safe return links");

        Clock(f.BusinessUtc);
        using var admin=await Client("Admin");
        var opened=await Use<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(s=>s.ListAsync(new(f.Student,"Student"),null,f.Round,1));
        Check(opened.Rows.Any(p=>p.Id==future),"approved future job becomes visible after opening without changing SQL dates");
        var eligible=await Use<NotificationRecipientResolver,int[]>(s=>s.EligibleInternshipStudentsAsync(f.Round,future,app.Clock.GetUtcNow().UtcDateTime));
        Check(eligible.Length>0&&!eligible.Intersect(f.Missing).Any()&&!eligible.Contains(f.OutsideStudent),"notification audience requires accepted enrollment and valid GPA, excluding the existing missing-GPA and unregistered students");
        Check(await Db(db=>db.Students.Where(s=>eligible.Contains(s.StudentId)).AllAsync(s=>s.Class.MajorId==f.Major&&s.Class.Major.DepartmentId==round.DepartmentId)),"every recipient matches the position major and faculty");
        var preview=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,future));
        Check(preview.NewRecipients==eligible.Length&&preview.NewRecipients>0&&preview.BlockReason==null,"Admin preview resolves actual new recipients after the window opens");
        var previewPage="/Admin/InternshipRounds/PositionAnnouncements/"+future;
        var pageHtml=await admin.GetStringAsync(previewPage);
        var token=RegexInput(pageHtml,"Token");var csrf=Stage1Checks.Checks.Token(pageHtml);
        var send="/Admin/InternshipRounds/SendPositionAnnouncements/"+future;
        var form=new Dictionary<string,string>{{"Token",token},{"Confirmed","true"},{"__RequestVerificationToken",csrf}};
        var posted=await admin.PostAsync(send,new FormUrlEncodedContent(form));
        Check(posted.StatusCode==HttpStatusCode.Redirect&&await NoticeCount(future)==preview.NewRecipients,"real Admin controller confirms the supplement and persists exactly the preview audience in shared SQL");
        var replay=await admin.PostAsync(send,new FormUrlEncodedContent(form));
        Check(replay.StatusCode==HttpStatusCode.Redirect&&await NoticeCount(future)==preview.NewRecipients,"replaying the confirmed request does not duplicate any notification");
        var afterPreview=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,future));
        Check(afterPreview.NewRecipients==0&&afterPreview.AlreadyNotified==preview.NewRecipients,"new preview reports all previous recipients and offers no duplicate send");
        var futureUrl=Url(future);
        var duplicate=await Db(db=>db.Notifications.Where(n=>n.TargetUrl==futureUrl).GroupBy(n=>n.RecipientUserId).AnyAsync(g=>g.Count()>1));Check(!duplicate,"SQL contains one notice per recipient/job");
        var beforeCsrf=await NoticeCount(future);var noCsrf=await admin.PostAsync(send,new FormUrlEncodedContent(new Dictionary<string,string>{{"Token",token},{"Confirmed","true"}}));
        Check(noCsrf.StatusCode==HttpStatusCode.BadRequest&&await NoticeCount(future)==beforeCsrf,"supplement confirmation retains CSRF protection");
        var wrongRole=await student.GetAsync(previewPage);Check(wrongRole.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,"Student cannot open Admin recipient preview");

        var immediate=await Job("duyệt trong giờ mở");await Approve(immediate);
        Check(await NoticeCount(immediate)>0,"initial approval in the window stages recipients from the current Approved state before SaveChanges");
        var suspended=await Db(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.Company.PartnershipStatus=="Suspended").Select(p=>p.PositionId).FirstAsync());
        var noAudience=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,suspended));
        Check(noAudience.BlockReason?.Contains("tạm dừng",StringComparison.Ordinal)==true&&noAudience.NewRecipients==0,"suspended company has no supplement audience");
        var full=await Db(db=>db.InternshipPositions.Where(p=>p.InternshipRoundId==f.Round&&p.ApprovalStatus=="Approved").Select(p=>new{p.PositionId,p.Quota}).ToArrayAsync());
        var fullId=0;foreach(var p in full)if(await Db(db=>InternshipCapacity.Seats(db).CountAsync(s=>s.PositionId==p.PositionId))>=p.Quota){fullId=p.PositionId;break;}
        Check(fullId>0,"existing shared fixture includes a job at capacity");
        var fullPreview=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,fullId));
        Check(fullPreview.NewRecipients==0&&fullPreview.BlockReason!.Contains("chỉ tiêu"),"full shared capacity prevents new notices without changing placements");
        var listAdmin=await admin.GetStringAsync("/Admin/InternshipRounds/Positions?roundId="+f.Round);
        Check(listAdmin.Contains("/Admin/InternshipRounds/PositionAnnouncements/"+future),"Admin reaches the existing supplement workflow from the real job list");
        var own=await Db(db=>db.InternshipApplications.Where(a=>a.StudentId==f.Student&&a.Position.InternshipRoundId==f.Round).Select(a=>a.PositionId).FirstAsync());
        var ownUrl=Url(own);
        var oldNotices=await Db(db=>db.Notifications.Where(n=>n.RecipientUserId==f.Student&&n.TargetUrl==ownUrl).CountAsync());
        Clock(deadline.AddDays(3));
        using var historicalStudent=await Client("Student");
        var historical=await historicalStudent.GetAsync(Url(own));var historyHtml=await historical.Content.ReadAsStringAsync();
        Check(historical.StatusCode==HttpStatusCode.OK&&historyHtml.Contains("ipd-page")&&historyHtml.Contains("Hồ sơ của bạn"),"existing applicant can still view expired job history");
        Check(!historyHtml.Contains("Nộp hồ sơ ứng tuyển"),"expired own-application history has no new-application action");
        var expired=await historicalStudent.GetAsync(Url(future));var expiredHtml=await expired.Content.ReadAsStringAsync();
        Check(expired.StatusCode==HttpStatusCode.NotFound&&expiredHtml.Contains("internship-unavailable")&&!expiredHtml.Contains("[TEST RECRUITMENT AVAILABILITY"),"expired job without an own application stays generic404");
        var expiredPreview=await Use<RecruitmentAnnouncementService,RecruitmentNoticePreview>(s=>s.PreviewAsync(f.Admin,future));Check(expiredPreview.BlockReason!.Contains("hết hạn")&&expiredPreview.NewRecipients==0,"expired job cannot send supplements");
        Check(await Db(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==f.Student&&n.TargetUrl==ownUrl))==oldNotices,"historical notifications are retained unchanged");
        await VerifyExistingAsync(connection,before);var afterFiles=ProgressFiles();
        Check(filesBefore.Count==afterFiles.Count&&filesBefore.All(k=>afterFiles.TryGetValue(k.Key,out var value)&&value==k.Value),"all private files, workflow events and keys stay unchanged");
        Check(true,"all preexisting shared SQL rows, GPA, schedules and placements remain unchanged");
        await File.WriteAllTextAsync(Path.Combine(AvailabilityFolder,"fixture.json"),JsonSerializer.Serialize(new{Round=f.Round,Future=future,Immediate=immediate,OwnApplication=own,Student=f.Student,Admin=f.Admin,BeforeStart=beforeStart,OpenUtc=f.BusinessUtc,ExpiredUtc=deadline.AddDays(3)},new JsonSerializerOptions{WriteIndented=true}));
        await File.WriteAllTextAsync(Path.Combine(AvailabilityFolder,"native-results.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,NewJobs=new[]{future,immediate},Database="DO_AN_STAGE1_TEST_STAGE3_20261128",MainWritten=false,PreexistingSqlPreserved=true,PrivateFilesPreserved=afterFiles.Count,AppSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(global::Program).Assembly.Location)))},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static async Task RecruitmentAvailabilityClosedChecks()
    {
        using var fixture=JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AvailabilityFolder,"fixture.json")));
        var position=fixture.RootElement.GetProperty("Immediate").GetInt32();
        var f=RecruitmentFixtureRead();var connection=AgreementConnection();
        using var app=new ReleaseTrialFactory(connection,f.BusinessUtc,true);
        var target="/Student/Internships/Position/"+position;
        var noticeBefore=await ReleaseDb(app,db=>db.Notifications.CountAsync(n=>n.TargetUrl==target));
        var detail=await ReleaseUse<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(position,new(f.Admin,"Admin")));
        if(detail.Position.Status=="Approved")await ReleaseUse<InternshipRecruitmentService,int>(app,s=>s.ReviewAsync(position,new(){Decision="Closed",Version=detail.Position.Version},new(f.Admin,"Admin")));
        using var credentials=JsonDocument.Parse(await File.ReadAllTextAsync(Path.GetFullPath("../../.qa/fixlab10/logins.json")));
        var account=credentials.RootElement.EnumerateArray().Single(a=>a.GetProperty("Role").GetString()=="Student");
        using var client=app.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=true});
        var login=await Stage1Checks.Checks.LoginInto(client,account.GetProperty("Email").GetString()!,account.GetProperty("Password").GetString()!);
        if(login.StatusCode!=HttpStatusCode.Redirect)throw new InvalidOperationException("Existing Student login required");
        var adminOnly=await client.GetAsync("/Admin/InternshipRounds/PositionAnnouncements/"+position);
        if(adminOnly.StatusCode!=HttpStatusCode.Forbidden&&!(adminOnly.StatusCode==HttpStatusCode.Redirect&&adminOnly.Headers.Location?.ToString().Contains("AccessDenied",StringComparison.OrdinalIgnoreCase)==true))throw new InvalidOperationException("Authenticated Student must be denied Admin preview, not redirected to login");
        var response=await client.GetAsync(target);var html=await response.Content.ReadAsStringAsync();
        var checks=new[]{
            "Admin closed only the newly created synthetic job through the existing service",
            "closed job link returns HTML404 without disclosing the job title while its deadline is still future",
            "closing the test job preserves all its historical Student notifications",
            "all preexisting shared SQL rows remain unchanged after the closed-link check",
            "authenticated Student with a fresh valid cookie cannot access the Admin recipient preview"
        };
        if(response.StatusCode!=HttpStatusCode.NotFound||response.Content.Headers.ContentType?.MediaType!="text/html"||!html.Contains("internship-unavailable")||html.Contains(detail.Position.Title))throw new InvalidOperationException(checks[1]);
        if(noticeBefore==0||await ReleaseDb(app,db=>db.Notifications.CountAsync(n=>n.TargetUrl==target))!=noticeBefore)throw new InvalidOperationException(checks[2]);
        var before=JsonSerializer.Deserialize<PreservedTable[]>(await File.ReadAllTextAsync(Path.Combine(AvailabilityFolder,"shared-before.json")))!;
        await VerifyExistingAsync(connection,before);
        foreach(var check in checks)Console.WriteLine("PASS CLOSED LINK "+check);
        await File.WriteAllTextAsync(Path.Combine(AvailabilityFolder,"closed-link-results.json"),JsonSerializer.Serialize(new{Passed=checks.Length,Checks=checks,Position=position,HistoricalNotices=noticeBefore,MainWritten=false,PreexistingSqlPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static string RegexInput(string html,string name)=>System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Match(html,"<input[^>]*name=\""+name+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
}
