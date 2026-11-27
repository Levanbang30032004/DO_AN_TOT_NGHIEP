using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using System.Text;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static FormFile Pdf() {
        var data=Encoding.ASCII.GetBytes("%PDF-1.4\nfixture\n%%EOF");
        return new(new MemoryStream(data),0,data.Length,"File","fixture.pdf") {Headers=new HeaderDictionary(),ContentType="application/pdf"};
    }
    private static async Task Business(TestApp app,Checks c,Fixture f)
    {
        using var admin=await c.Login("admin");using var guest=app.Client();
        var registration=await Checks.Post(guest,"/Account/RegisterEmployer","/Account/RegisterEmployer",new() {
            ["FullName"]="Fixture new employer",["Email"]="new-notify@example.invalid",["PhoneNumber"]="0900000050",["CompanyName"]="Memory company",["TaxCode"]="MEMORY",["Address"]="Fixture",["Password"]=TestApp.Password,["ConfirmPassword"]=TestApp.Password });
        c.That(Checks.Redirect(registration),"Employer registers through actual form");
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Admin && n.Title=="Doanh nghiệp đăng ký chờ duyệt")),"New employer registration notifies active Admin");
        var now=app.Clock.GetUtcNow().UtcDateTime;
        var hiringRound=await app.ReadAsync(async db=> {
            var previous=await db.InternshipRounds.FindAsync(f.InternshipRound);
            var round=new InternshipRound {TermId=previous!.TermId,DepartmentId=f.Department,RoundName="Memory hiring open",RegistrationStart=now.AddDays(-1),RegistrationEnd=now.AddDays(15),InternshipStart=DateOnly.FromDateTime(now.AddDays(16)),InternshipEnd=DateOnly.FromDateTime(now.AddDays(50)),Status="Open"};
            db.InternshipRounds.Add(round);(await db.Lecturers.FindAsync(f.Teacher))!.MaxInternshipQuota=20;await db.SaveChangesAsync();return round.InternshipRoundId;
        });
        var position=await Use<InternshipRecruitmentService,int>(app,s=>s.SaveAsync(0,new() {RoundId=hiringRound,Title="Notify new position",Description="Fixture",Requirements="Fixture",Quota=5,Deadline=now.AddHours(7).AddDays(4)},new(f.Employer,AppRoles.Employer)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Admin && n.TargetUrl=="/Admin/InternshipRounds/Position/"+position)),"Employer position submission gives Admin a review task");
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.TargetUrl=="/Student/Internships/Position/"+position)),"Pending position is never advertised to students");
        var details=await Use<InternshipRecruitmentService,InternshipPositionDetails>(app,s=>s.DetailsAsync(position,new(f.Admin,AppRoles.Admin)));
        var review=new InternshipDecisionForm {Version=details.Position.Version,Decision="Approved"};
        await Use<InternshipRecruitmentService,int>(app,s=>s.ReviewAsync(position,review,new(f.Admin,AppRoles.Admin)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Employer && n.Title=="Kết quả xét duyệt tin tuyển")),"Approved position owner receives result");
        var studentRecipients=await app.ReadAsync(db=>db.Notifications.Where(n=>n.TargetUrl=="/Student/Internships/Position/"+position).Select(n=>n.RecipientUserId).ToArrayAsync());
        var outsideId=await c.Id("student2");
        c.That(studentRecipients.Contains(f.Member) && !studentRecipients.Contains(outsideId),"Only eligible active students in correct department receive approved position");
        var count=await Count(app);try { await Use<InternshipRecruitmentService,int>(app,s=>s.ReviewAsync(position,review,new(f.Admin,AppRoles.Admin)));c.That(false,"Repeated review must fail"); } catch(InternshipRuleException) { c.That(true,"Repeated position review rejected"); }
        c.That(await Count(app)==count,"Rejected replay adds no position notifications");
        var application=await Use<InternshipRecruitmentService,int>(app,s=>s.ApplyAsync(position,new() {Cv=Pdf()},new(f.Member,AppRoles.Student)));
        c.That(await app.ReadAsync(db=>db.Notifications.Where(n=>n.Title=="Có hồ sơ ứng tuyển mới").AllAsync(n=>n.RecipientUserId==f.Employer)),"Application notifies only the owning employer");
        var applications=await Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(new(f.Employer,AppRoles.Employer),null,hiringRound,1));
        await Use<InternshipRecruitmentService,int>(app,s=>s.DecideApplicationAsync(application,new() {Version=applications.Rows.Single(r=>r.Id==application).Version,Decision="Confirmed"},new(f.Employer,AppRoles.Employer)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Kết quả ứng tuyển thực tập" && n.RecipientUserId==f.Member)),"Student receives confirmed application result");
        var placementId=await app.ReadAsync(db=>db.InternshipPlacements.Where(p=>p.ApplicationId==application).Select(p=>p.PlacementId).SingleAsync());
        var placement=await Use<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(placementId,new(f.Admin,AppRoles.Admin)));
        await Use<InternshipPlacementService,int>(app,s=>s.AssignAsync(placementId,new() {Version=placement.Placement.Version,LecturerId=f.Teacher},new(f.Admin,AppRoles.Admin)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Teacher && n.TargetUrl=="/Lecturer/Internships/Placement/"+placementId)),"New supervisor receives assignment notification");
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Member && n.TargetUrl=="/Student/Internships/Placement/"+placementId)),"Student receives changed internship supervisor");
        var start=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==f.InternshipRound).Select(r=>r.InternshipStart).SingleAsync());
        await Use<InternshipPlacementService,int>(app,s=>s.AddDiaryAsync(f.Placement,new() {Week=1,Start=start,End=start.AddDays(1),Tasks="Fixture diary"},new(f.Student,AppRoles.Student)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Teacher && n.Title=="Có nhật ký thực tập mới")) && await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Employer && n.Title=="Có nhật ký thực tập mới")),"Diary submission notifies current lecturer and company");
        var report=await Use<InternshipPlacementService,int>(app,s=>s.SubmitReportAsync(f.Placement,new() {Type="Final",File=Pdf()},new(f.Student,AppRoles.Student)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Có báo cáo thực tập cần xem" && n.RecipientUserId==f.Teacher)),"Internship report submission notifies supervisor");
        var reporting=await Use<InternshipPlacementService,InternshipPlacementDetails>(app,s=>s.DetailsAsync(f.Placement,new(f.Teacher,AppRoles.Lecturer)));
        await Use<InternshipPlacementService,int>(app,s=>s.ReviewReportAsync(report,new() {Version=reporting.Reports.Single(r=>r.Id==report).Version,Note="Please revise",RequireRevision=true},new(f.Teacher,AppRoles.Lecturer)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Báo cáo thực tập có phản hồi" && n.RecipientUserId==f.Student)),"Report revision feedback notifies its student");
        var groupReport=await Use<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(f.Student,AppRoles.Student)));
        var milestone=groupReport.Milestones.First();
        await Use<ThesisReportService,int>(app,s=>s.SubmitAsync(f.Group,new() {Version=groupReport.Version,MilestoneId=milestone.Id,WorkCompleted="Fixture",Difficulties="None",NextPlan="Fixture next",Report=Pdf()},new(f.Student,AppRoles.Student)));
        c.That(await app.ReadAsync(db=>db.Notifications.Where(n=>n.Title=="Có báo cáo khóa luận cần phản hồi").Select(n=>n.RecipientUserId).Distinct().CountAsync())==2,"Thesis resubmission notifies the two currently assigned teachers");
        var teacherReports=await Use<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(f.Teacher,AppRoles.Lecturer)));
        var latest=teacherReports.Reports.Where(r=>r.MilestoneId==milestone.Id).OrderByDescending(r=>r.Version).First();
        await Use<ThesisReportService,int>(app,s=>s.FeedbackAsync(f.Group,latest.Id,new() {Version=latest.VersionToken,Decision="NeedsRevision",Content="Fixture feedback"},new(f.Teacher,AppRoles.Lecturer)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Báo cáo khóa luận có phản hồi" && n.RecipientUserId==f.Member)),"Group feedback reaches active members including offline member");
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Student))!.Gpa=3m;await db.SaveChangesAsync();return 0;}); // RAM fixture for new official-approval guard.
        var assignment=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(f.MatchingGroup,new(f.Admin,AppRoles.Admin)));
        await Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(f.MatchingGroup,new() {Version=assignment.Preferences.Version,RegistrationId=assignment.Preferences.Wishes.Single().Id,SupervisorId=f.Teacher},new(f.Admin,AppRoles.Admin)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Phân công khóa luận được cập nhật" && n.RecipientUserId==f.Teacher && n.TargetUrl=="/Lecturer/Thesis/Reports/"+f.MatchingGroup)),"Assigned thesis teacher receives new assignment before pending FK changes are saved");
        var milestones=await Use<ThesisMilestoneService,ThesisMilestonePage>(app,s=>s.ListAsync(f.ThesisRound,new(f.Admin,AppRoles.Admin)));var last=milestones.Rows.Last();
        await Use<ThesisMilestoneService,int>(app,s=>s.SaveAsync(f.ThesisRound,last.Id,new() {Version=milestones.Version,Name=last.Name,Order=last.Order,DueDate=last.Due.AddHours(7).AddDays(1)},new(f.Admin,AppRoles.Admin)));
        c.That(await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title=="Mốc báo cáo khóa luận được cập nhật" && n.RecipientUserId==f.Student)),"Changed official milestone deadline notifies assigned groups");
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.RecipientUserId==f.Student && (n.Message.Contains("8.25") || n.Message.Contains("6.75") || n.Title.Contains("công bố điểm")))),"Business notifications contain no unpublished scores");
    }
}
