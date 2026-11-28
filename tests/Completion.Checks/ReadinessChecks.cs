using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;
internal static partial class Entry
{
    private static async Task Readiness(TestApp app,Checks c,Fixture f)
    {
        using var admin=await c.Login("admin");using var student=await c.Login("student");
        var page=await admin.GetAsync($"/Admin/RoundReadiness?module=Internship&id={await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.PlacementId==f.Placement).Select(p=>p.InternshipRoundId).SingleAsync())}");
        c.That(page.StatusCode==HttpStatusCode.OK && Checks.Decode(await page.Content.ReadAsStringAsync()).Contains("Xem trước chất lượng dữ liệu học vụ"),"Admin can inspect read-only academic readiness and existing-record impact");
        c.That(Checks.Denied(await student.GetAsync("/Admin/RoundReadiness?module=Thesis&id=1")),"Readiness preview is Admin-only");
        c.That((await admin.GetAsync("/Admin/RoundReadiness?module=Wrong&id=1")).StatusCode==HttpStatusCode.NotFound,"Readiness rejects unknown module");
        var now=app.Clock.GetUtcNow().UtcDateTime;
        var id=await Use<ThesisRoundService,int>(app,s=>s.SaveAsync(0,new(){Name="Completion empty Draft",DepartmentId=f.Department,TermId=1,MaxGroupSize=3,TopicProposalEnd=now.AddHours(7).AddMinutes(-10),RegistrationStart=now.AddHours(7).AddMinutes(-1),RegistrationEnd=now.AddHours(7).AddDays(7),DefenseDate=DateOnly.FromDateTime(now.AddDays(40))},new(f.Admin,AppRoles.Admin)));
        var readiness=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Thesis",id,new(f.Admin,AppRoles.Admin)));
        c.That(!readiness.CanOpen && readiness.Blockers.Any(x=>x.Contains("đề tài")),"No approved topic blocks opening and explains why");
        var edit=await Use<ThesisRoundService,ThesisRoundForm>(app,s=>s.EditAsync(id,new(f.Admin,AppRoles.Admin)));
        try{await Use<ThesisRoundService,int>(app,s=>s.SetStatusAsync(id,new(){Version=edit.Version!,Decision="Open"},new(f.Admin,AppRoles.Admin)));c.That(false,"Empty thesis should be blocked");}
        catch(ThesisRoundRuleException e){c.That(e.Status==422,"Direct POST/service also refuses an empty thesis round");}
        c.That(await app.ReadAsync(db=>db.ThesisRounds.AnyAsync(r=>r.ThesisRoundId==id && r.Status=="Draft")),"Rejected opening preserves editable Draft and all history");
        using var missing=new TestApp();await missing.SeedAsync();
        var r=await missing.ReadAsync(async db=>{var round=new InternshipRound{Term=new(){TermName="No official policy",AcademicYear="2026-2027",Semester=1,StartDate=DateOnly.FromDateTime(now),EndDate=DateOnly.FromDateTime(now.AddDays(50))},DepartmentId=await db.Lecturers.Select(l=>l.DepartmentId).SingleAsync(),RoundName="Missing real thresholds",Status="Draft",RegistrationStart=now,RegistrationEnd=now.AddDays(4),InternshipStart=DateOnly.FromDateTime(now.AddDays(5)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(30))};db.InternshipRounds.Add(round);await db.SaveChangesAsync();return round.InternshipRoundId;});
        var local=new Checks(missing,c);using var missingAdmin=await local.Login("admin");
        var html=Checks.Decode(await missingAdmin.GetStringAsync("/Admin/InternshipRounds"));
        c.That(html.Contains("GPA từ 2.0/4") && html.Contains("không xác nhận học vụ"),"Approved policy is explained independently of individual course enrollment");
        var localAdmin=await local.Id("admin");
        var model=await Use<RoundReadinessService,RoundReadinessViewModel>(missing,s=>s.PreviewAsync("Internship",r,new(localAdmin,AppRoles.Admin)));
        c.That(model.Configured && model.CanOpen && model.MissingEnrollment>0 && model.OfficiallyEligible==0,"Students missing course enrollment do not prevent opening a valid Draft and are never certified eligible");
        foreach (var expired in new[] { true, false }) {
            await missing.ReadAsync(async db => { var round = (await db.InternshipRounds.FindAsync(r))!;
                round.RegistrationStart = now.AddDays(expired ? -10 : 2); round.RegistrationEnd = now.AddDays(expired ? -1 : 1);
                await db.SaveChangesAsync(); return 0; });
            var invalidPreview = await Use<RoundReadinessService,RoundReadinessViewModel>(missing,s=>s.PreviewAsync("Internship",r,new(localAdmin,AppRoles.Admin)));
            var invalidRow = (await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(missing,s=>s.ListAsync(new(localAdmin,AppRoles.Admin),null,1))).Rows.Single();
            c.That(!invalidPreview.CanOpen && !invalidRow.CanOpen,"Preview and round list block invalid or expired opening: expired="+expired);
            try { await Use<InternshipRoundService,int>(missing,s=>s.SetStatusAsync(r,new(){Version=invalidRow.Version,Decision="Open"},new(localAdmin,AppRoles.Admin)));c.That(false,"Invalid round must not open"); }
            catch(InternshipRuleException error){c.That(error.Status==422,"Direct opening revalidates dates at the server: expired="+expired);}
            c.That(await missing.ReadAsync(async db=>await db.InternshipRounds.AnyAsync(x=>x.InternshipRoundId==r&&x.Status=="Draft")&&!await db.Notifications.AnyAsync()),"Rejected opening preserves Draft without sending notices: expired="+expired);
        }
    }
    private static async Task Upcoming(TestApp app,Checks c,Fixture f)
    {
        var now=app.Clock.GetUtcNow().UtcDateTime;
        var id=await Use<InternshipRoundService,int>(app,s=>s.SaveAsync(0,new(){Name="Completion future registration",DepartmentId=f.Department,TermId=1,RegistrationStart=now.AddHours(7).AddDays(2),RegistrationEnd=now.AddHours(7).AddDays(10),Start=DateOnly.FromDateTime(now.AddDays(11)),End=DateOnly.FromDateTime(now.AddDays(30))},new(f.Admin,AppRoles.Admin)));
        var row=(await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),"Completion future registration",1))).Rows.Single();
        await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(id,new(){Version=row.Version,Decision="Open"},new(f.Admin,AppRoles.Admin)));
        var target="/Student/Internships?roundId="+id;
        var notices=await app.ReadAsync(db=>db.Notifications.Where(n=>n.RecipientUserId==f.Student && n.TargetUrl==target).Select(n=>new{n.Title,n.Message}).ToArrayAsync());
        c.That(notices.Length==1 && notices[0].Title=="Lịch đăng ký đợt thực tập" && notices[0].Message.Contains("dự kiến"),"Opening early persists one future-schedule notice now for eligible Student");
        try{await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(id,new(){Version=row.Version,Decision="Open"},new(f.Admin,AppRoles.Admin)));c.That(false,"Replay must fail");}
        catch(InternshipRuleException e){c.That(e.Status==409,"Replay cannot create a second opening notice");}
        app.Clock.Advance(TimeSpan.FromDays(2));
        try{await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==f.Student && n.TargetUrl==target))==1,"Start-time scan/restart does not duplicate the schedule announcement");}
        finally{app.Clock.Advance(TimeSpan.FromDays(-2));}
        row=(await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),"Completion future registration",1))).Rows.Single();
        await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(id,new(){Version=row.Version,Decision="Closed"},new(f.Admin,AppRoles.Admin)));
        c.That((await Use<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(app,s=>s.ListAsync(new(f.Student,AppRoles.Student),null,id,1))).Total==0,"Old future schedule link never bypasses a now-Closed round");
    }
    private static async Task ErrorPages(TestApp app,Checks c)
    {
        using var guest=app.Client();
        c.That((await guest.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1",new StringContent(""))).StatusCode==HttpStatusCode.Unauthorized,
            "HTML status pages never replace unauthenticated SignalR negotiate's 401");
        using var client=await c.Login("student");
        foreach(var (url,status) in new[]{("/unknown-completion-route",404),("/Account/AccessDenied",403),("/Home/Error",500)}) {
            var response=await client.GetAsync(url);var html=Checks.Decode(await response.Content.ReadAsStringAsync());
            c.That((int)response.StatusCode==status && html.Contains("Về trang") && !html.Contains("StackTrace"),"Friendly status page preserves HTTP "+status+" and provides navigation");
        }
    }
}
