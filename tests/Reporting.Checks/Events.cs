using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Account.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace ReportingChecks;

internal static partial class Entry
{
    private static async Task Events(TestApp app, Checks c, Fixture f)
    {
        Task<int> Count() => app.ReadAsync(db=>db.Notifications.CountAsync());
        Task<int> CountFor(int user,string title) => app.ReadAsync(db=>db.Notifications.CountAsync(n=>n.RecipientUserId==user && n.Title==title));
        var baseline=await Count();
        c.That(await Use<RegistrationService,bool>(app,s=>s.ReviewAsync(f.PendingCompany,f.Admin,true,true,"Fixture")),"Approve company through existing service");
        c.That(await CountFor(f.PendingCompany,"Doanh nghiệp đã được duyệt")==1,"Approved company gets exactly one notification");
        c.That(!await Use<RegistrationService,bool>(app,s=>s.ReviewAsync(f.PendingCompany,f.Admin,true,true,"Replay")),"Repeated company approval is rejected");
        c.That(await Count()==baseline+1,"Repeated company request creates no notification");
        c.That(await Use<RegistrationService,bool>(app,s=>s.ReviewAsync(f.RejectedCompany,f.Admin,false,false,"Fixture rejection")),"Reject company through existing service");
        c.That(await CountFor(f.RejectedCompany,"Hồ sơ doanh nghiệp bị từ chối")==1,"Rejected company notification is stored without activating account");
        c.That(await app.ReadAsync(db=>db.Users.Where(u=>u.UserId==f.RejectedCompany).AllAsync(u=>!u.IsActive)),"Rejection never enables login");
        using(var rejected=app.Client()) c.That(!Checks.Redirect(await Checks.LoginInto(rejected,"rejectedcompany")),"Rejected account remains unable to enter protected inbox");

        var application=(await Use<InternshipRecruitmentService,InternshipPage<InternshipApplicationRow>>(app,s=>s.ApplicationsAsync(new(f.Employer,AppRoles.Employer),null,null,1))).Rows.Single(r=>r.Id==f.Application);
        var decision=new InternshipDecisionForm { Version=application.Version,Decision="Rejected",Note="Fixture reason" };
        await Use<InternshipRecruitmentService,int>(app,s=>s.DecideApplicationAsync(f.Application,decision,new(f.Employer,AppRoles.Employer)));
        c.That(await CountFor(f.Member,"Kết quả ứng tuyển thực tập")==1,"Application decision notifies only its student");
        baseline=await Count(); await Reject(c,()=>Use<InternshipRecruitmentService,int>(app,s=>s.DecideApplicationAsync(f.Application,decision,new(f.Employer,AppRoles.Employer))),"Replay application decision fails");
        c.That(await Count()==baseline,"Replay application result produces no duplicate notification");

        var invitePage=await Use<ThesisGroupService,ThesisGroupDetails>(app,s=>s.DetailsAsync(f.InviteGroup,f.Student));
        var invitation=new ThesisGroupInviteForm { Version=invitePage.Version,StudentCode="MEMBER" };
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse_notification BEFORE INSERT ON Notifications BEGIN SELECT RAISE(ABORT,'fixture notification failure'); END;"); return 0; });
        baseline=await Count();
        await Reject(c,()=>Use<ThesisGroupService,int>(app,s=>s.InviteAsync(f.InviteGroup,invitation,f.Student)),"Notification failure rolls back invitation transaction");
        c.That(await Count()==baseline && !await app.ReadAsync(db=>db.ThesisGroupMembers.AnyAsync(m=>m.GroupId==f.InviteGroup && m.StudentId==f.Member)),"No member or notification survives failed transaction");
        await app.ReadAsync(async db=> { await db.Database.ExecuteSqlRawAsync("DROP TRIGGER refuse_notification;"); return 0; });
        await Use<ThesisGroupService,int>(app,s=>s.InviteAsync(f.InviteGroup,invitation,f.Student));
        c.That(await CountFor(f.Member,"Lời mời tham gia nhóm khóa luận")==1,"Invited student receives invitation");
        baseline=await Count();await Reject(c,()=>Use<ThesisGroupService,int>(app,s=>s.InviteAsync(f.InviteGroup,invitation,f.Student)),"Old invitation request rejected");
        c.That(await Count()==baseline,"Invitation replay cannot duplicate a notice");
        using(var member=await c.Login("member")) {
            var destination="/Student/ThesisGroups?roundId="+invitePage.RoundId;
            var html=await member.GetStringAsync("/Notifications");c.That(html.Contains(destination),"Invitation notification has safe business destination");
            c.That((await member.GetAsync(destination)).IsSuccessStatusCode,"Invited recipient may open invitation list for correct round");
        }
        var groupPage=await Use<ThesisGroupService,ThesisGroupPage>(app,s=>s.ListAsync(f.Member,invitePage.RoundId,1));
        var respond=new ThesisGroupActionForm { Version=groupPage.Invitations.Single().Version };
        await Use<ThesisGroupService,int>(app,s=>s.RespondAsync(f.InviteGroup,respond,f.Member,true));
        c.That(await CountFor(f.Student,"Lời mời nhóm đã được chấp nhận")==1,"Group leader receives invitation response");
        baseline=await Count();await Reject(c,()=>Use<ThesisGroupService,int>(app,s=>s.RespondAsync(f.InviteGroup,respond,f.Member,true)),"Accepted invitation replay rejected");
        c.That(await Count()==baseline,"Invitation response replay cannot duplicate a notice");

        foreach(var (topicId,outcome) in new[] {(f.PendingTopic,"Approved"),(f.RejectedTopic,"Rejected")}) {
            var detail=await Use<ThesisTopicService,ThesisTopicDetails>(app,s=>s.DetailsAsync(topicId,new(f.Admin,AppRoles.Admin)));
            var review=new ThesisTopicReviewForm { Version=detail.Version,Decision=outcome,Note="Fixture reason" };
            await Use<ThesisTopicService,int>(app,async s=> { await s.ReviewAsync(topicId,review,new(f.Admin,AppRoles.Admin));return 0; });
            c.That(await CountFor(f.Teacher,outcome=="Approved"?"Đề tài đã được duyệt":"Đề tài bị từ chối")==1,"Topic decision notifies assigned lecturer: "+outcome);
            baseline=await Count();await Reject(c,()=>Use<ThesisTopicService,int>(app,async s=> { await s.ReviewAsync(topicId,review,new(f.Admin,AppRoles.Admin));return 0; }),"Repeated topic decision rejected");
            c.That(await Count()==baseline,"Repeated topic decision leaves inbox unchanged");
        }
        app.UseAcceptedThesisEnrollments=true;
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Student))!.Gpa=3m;await db.SaveChangesAsync();return 0;}); // Synthetic official-approval fixture only.
        var assignment=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(f.MatchingGroup,new(f.Admin,AppRoles.Admin)));
        var assignmentForm=new ThesisAssignmentForm { Version=assignment.Preferences.Version,RegistrationId=assignment.Preferences.Wishes.Single().Id,SupervisorId=f.Teacher };
        await Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(f.MatchingGroup,assignmentForm,new(f.Admin,AppRoles.Admin)));
        c.That(await CountFor(f.Student,"Nhóm đã được ghép đề tài")==1,"Matched group members are notified after allocation");
        baseline=await Count();await Reject(c,()=>Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(f.MatchingGroup,assignmentForm,new(f.Admin,AppRoles.Admin))),"Repeated matching confirmation rejected");
        c.That(await Count()==baseline,"Repeated match produces no notification");

        var reports=await Use<ThesisReportService,ThesisReportPage>(app,s=>s.DetailsAsync(f.Group,new(f.Teacher,AppRoles.Lecturer),1));
        var submission=reports.Reports.Single(r=>r.Id==f.Submission);
        var feedback=new ThesisFeedbackForm { Version=submission.VersionToken,Decision="NeedsRevision",Content="Fixture feedback" };
        await Use<ThesisReportService,int>(app,s=>s.FeedbackAsync(f.Group,f.Submission,feedback,new(f.Teacher,AppRoles.Lecturer)));
        c.That(await CountFor(f.Student,"Báo cáo khóa luận có phản hồi")==1 && await CountFor(f.Member,"Báo cáo khóa luận có phản hồi")==1,"Lecturer feedback notifies every active member exactly once");
        baseline=await Count();await Reject(c,()=>Use<ThesisReportService,int>(app,s=>s.FeedbackAsync(f.Group,f.Submission,feedback,new(f.Teacher,AppRoles.Lecturer))),"Feedback replay rejected by current version");
        c.That(await Count()==baseline,"Feedback replay leaves notifications unchanged");
        c.That(!await app.ReadAsync(db=>db.Notifications.AnyAsync(n=>n.Title.Contains("công bố") || n.Title.Contains("điểm"))),"No grade-publication notification is generated");
    }
}
