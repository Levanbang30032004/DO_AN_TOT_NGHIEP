using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using System.Net;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Stage4Checks;

internal static partial class Entry
{
    private static async Task RuntimeConditions(TestApp app,Checks c,Fixture f)
    {
        using(var missing=new TestApp()) {
            await missing.SeedAsync();var localChecks=new Checks(missing,c);using var admin=await localChecks.Login("admin");
            var r=await missing.ReadAsync(async db=>{var now=missing.Clock.GetUtcNow().UtcDateTime;var d=await db.Departments.FirstAsync();var t=new AcademicTerm {TermName="No policy fixture",AcademicYear="2026-2027",Semester=1,StartDate=DateOnly.FromDateTime(now),EndDate=DateOnly.FromDateTime(now.AddDays(90))};var round=new InternshipRound {Term=t,DepartmentId=d.DepartmentId,RoundName="No eligibility policy",Status="Draft",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(5),InternshipStart=DateOnly.FromDateTime(now.AddDays(6)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(45))};db.InternshipRounds.Add(round);await db.SaveChangesAsync();return round.InternshipRoundId;});
            var html=await admin.GetStringAsync("/Admin/InternshipRounds");
            c.That(Checks.Decode(html).Contains("Chưa có điều kiện GPA/tín chỉ hợp lệ"),"Missing production-style policy is explained on the round list");
            var form=await missing.ReadAsync(async db=>{var actor=await db.Users.Where(u=>u.Email=="admin@example.invalid").Select(u=>u.UserId).SingleAsync();return (await new InternshipRoundService(db,new(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()),missing.Clock).ListAsync(new(actor,AppRoles.Admin),null,1)).Rows.Single(x=>x.Id==r).Version;});
            var response=await Checks.Post(admin,"/Admin/InternshipRounds","/Admin/InternshipRounds/SetStatus/"+r,new() {["Version"]=form,["Decision"]="Open"});
            c.That(response.StatusCode==HttpStatusCode.UnprocessableEntity && Checks.Decode(await response.Content.ReadAsStringAsync()).Contains("GPA/tín chỉ"),"Actual form cannot open internship registration without configured thresholds");
        }
        using var student=await c.Login("student");using var teacher=await c.Login("lecturer");using var adminClient=await c.Login("admin");
        var position=await app.ReadAsync(db=>db.InternshipPositions.Where(p=>p.Title=="Usability approved role").Select(p=>p.PositionId).SingleAsync());
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Student))!.DefaultCvUrl="internship/cv/synthetic-unavailable.pdf";await db.SaveChangesAsync();return 0;});
        var apply=await student.GetStringAsync("/Student/Internships/Apply/"+position);
        c.That(apply.Contains("name=\"Cv\"") && apply.Contains("type=\"file\""),"CV upload is required on each application despite DefaultCvUrl existing in schema");
        var withoutCv=await Checks.Post(student,"/Student/Internships/Apply/"+position,"/Student/Internships/Apply/"+position,new());
        c.That(withoutCv.StatusCode==HttpStatusCode.UnprocessableEntity,"DefaultCvUrl does not bypass the missing uploaded CV check");
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Student))!.DefaultCvUrl=null;await db.SaveChangesAsync();return 0;});
        var placement=await student.GetStringAsync("/Student/Internships/Placement/"+f.Placement);
        c.That(!placement.Contains("name=\"AcceptanceLetterUrl\"") && !placement.Contains("name=\"InternshipPlanUrl\""),"Placement UI has no acceptance-letter or internship-plan upload form");
        foreach(var route in new[] {"/Student/Internships/AcceptanceLetter/","/Student/Internships/Plan/","/InternshipFiles/acceptance/","/InternshipFiles/plan/"})
            c.That((await student.GetAsync(route+f.Placement)).StatusCode==HttpStatusCode.NotFound,"No current paperwork endpoint: "+route);
        using(var rejected=app.Client()) {
            var login=await Checks.LoginInto(rejected,"rejected");
            c.That(string.IsNullOrEmpty(Checks.SessionCookie(login)) && Checks.Denied(await rejected.GetAsync("/Notifications")),"Rejected Employer cannot sign in or read its persisted rejection notice");
            c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUser.Email=="rejected@example.invalid")),"Rejection-notice limitation is an access issue, not missing persisted data");
        }
        var early=await app.ReadAsync(async db=>{var now=app.Clock.GetUtcNow().UtcDateTime;var round=new InternshipRound {TermId=await db.AcademicTerms.Select(t=>t.TermId).FirstAsync(),DepartmentId=f.Department,RoundName="Usability early opening",Status="Draft",RegistrationStart=now.AddDays(2),RegistrationEnd=now.AddDays(12),InternshipStart=DateOnly.FromDateTime(now.AddDays(13)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(50))};db.InternshipRounds.Add(round);await db.SaveChangesAsync();return round.InternshipRoundId;});
        var row=(await Use<InternshipRoundService,InternshipPage<InternshipRoundRow>>(app,s=>s.ListAsync(new(f.Admin,AppRoles.Admin),"Usability early opening",1))).Rows.Single();
        await Use<InternshipRoundService,int>(app,s=>s.SetStatusAsync(early,new() {Version=row.Version,Decision="Open"},new(f.Admin,AppRoles.Admin)));
        c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==f.Student && n.TargetUrl=="/Student/Internships?roundId="+early && n.Title=="Lịch đăng ký đợt thực tập"))==1,"Opening internship before RegistrationStart announces the future schedule");
        await app.ReadAsync(async db=>{db.InternshipPositions.Add(new() {InternshipRoundId=early,CompanyId=f.Employer,Title="Usability early approved",Description="Synthetic",Requirements="Synthetic",Quota=3,Deadline=app.Clock.GetUtcNow().UtcDateTime.AddDays(8),ApprovalStatus="Approved",CreatedAt=app.Clock.GetUtcNow().UtcDateTime});await db.SaveChangesAsync();return 0;});
        var advance=TimeSpan.FromDays(2)+TimeSpan.FromMinutes(1);app.Clock.Advance(advance);
        try {
            c.That((await Use<InternshipRecruitmentService,InternshipPage<InternshipPositionRow>>(app,s=>s.ListAsync(new(f.Student,AppRoles.Student),"Usability early approved",early,1))).Total==1,"Early-opened round becomes usable at its start without another Open transition");
            await Use<DeadlineReminderService,int>(app,s=>s.RunOnceAsync());
            c.That(await app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==f.Student && n.TargetUrl=="/Student/Internships?roundId="+early))==1,"Browsing and reminder startup do not duplicate the schedule notification");
        } finally {app.Clock.Advance(-advance);}
        var emptyRound=await Use<ThesisRoundService,int>(app,s=>s.SaveAsync(0,new() {Name="Usability empty thesis",TermId=1,DepartmentId=f.Department,MaxGroupSize=3,TopicProposalEnd=app.Clock.GetUtcNow().UtcDateTime.AddMinutes(-10).AddHours(7),RegistrationStart=app.Clock.GetUtcNow().UtcDateTime.AddMinutes(-5).AddHours(7),RegistrationEnd=app.Clock.GetUtcNow().UtcDateTime.AddDays(5).AddHours(7),DefenseDate=DateOnly.FromDateTime(app.Clock.GetUtcNow().UtcDateTime.AddDays(40))},new(f.Admin,AppRoles.Admin)));
        var edit=await Use<ThesisRoundService,ThesisRoundForm>(app,s=>s.EditAsync(emptyRound,new(f.Admin,AppRoles.Admin)));
        try {await Use<ThesisRoundService,int>(app,s=>s.SetStatusAsync(emptyRound,new() {Version=edit.Version!,Decision="Open"},new(f.Admin,AppRoles.Admin)));c.That(false,"Empty round opening should be blocked");}
        catch(ThesisRoundRuleException e){c.That(e.Status==422,"Readiness guard prevents opening an empty thesis round");}
        c.That(await app.ReadAsync(db=>db.ThesisRounds.AnyAsync(r=>r.ThesisRoundId==emptyRound && r.Status=="Draft" && !r.ThesisTopics.Any())),"Rejected empty round stays editable as Draft");
        c.That((await Use<ThesisRoundService,ThesisRoundForm>(app,s=>s.EditAsync(emptyRound,new(f.Admin,AppRoles.Admin)))).Id==emptyRound,"Admin can repair rejected opening while it remains Draft");
        var blocked=await Use<ThesisTopicService,ThesisTopicForm>(app,async s=>{var form=new ThesisTopicForm();await s.PopulateAsync(form,new(f.Teacher,AppRoles.Lecturer));return form;});
        c.That(blocked.Rounds.All(r=>r.Id!=emptyRound),"Open round after proposal cutoff has no Lecturer proposal option");
        using(var publicClient=app.Client()) {
            c.That(!Checks.Decode(await publicClient.GetStringAsync("/Home/About")).Contains("chấm điểm theo rubric và công bố điểm chưa được triển khai"),"About no longer denies existing grading/publication features");
            var guide=Checks.Decode(await publicClient.GetStringAsync("/Home/Guide"));
            c.That(guide.Contains("công bố") && guide.Contains("đính chính") && !guide.Contains("<strong>Chưa triển khai:</strong> chấm điểm theo rubric"),"Guide describes publication and the pending correction workflow accurately");
        }
    }
}
