using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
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
    private static async Task ThesisAcademicChecks(TestApp app, Checks c, Fixture f)
    {
        var now = app.Clock.GetUtcNow();
        var ids = await app.ReadAsync(async db => {
            var round = new ThesisRound {RoundName="Course-list thesis fixture",TermId=1,DepartmentId=f.Department,MaxGroupSize=3,Status="Open",
                TopicProposalEnd=now.UtcDateTime.AddDays(-2),RegistrationStart=now.UtcDateTime.AddDays(-1),RegistrationEnd=now.UtcDateTime.AddDays(4),DefenseDate=DateOnly.FromDateTime(now.UtcDateTime.AddDays(30))};
            db.ThesisRounds.Add(round); await db.SaveChangesAsync();
            var topic = new ThesisTopic {ThesisRound=round,Title="Course-list thesis topic",Description="Synthetic",LecturerId=f.Teacher,MaxGroupCount=3,MaxStudentsPerGroup=3,ApprovalStatus="Approved",CreatedAt=now.UtcDateTime};
            var group = new ThesisGroup {ThesisRound=round,GroupName="Course-list thesis group",GroupType="Group",Status="Forming",CreatedAt=now.UtcDateTime};
            foreach (var id in new[] { f.Student, f.Peer }) {
                var profile = (await db.Students.FindAsync(id))!; profile.Gpa=2m; profile.AccumulatedCredits=0;
                group.ThesisGroupMembers.Add(new(){StudentId=id,ThesisRoundId=round.ThesisRoundId,MemberStatus="Active",MemberRole=id==f.Student?"Leader":"Member",JoinedAt=now.UtcDateTime});
            }
            db.ThesisTopics.Add(topic); db.ThesisGroups.Add(group); await db.SaveChangesAsync();
            return (Round:round.ThesisRoundId,Group:group.GroupId,Topic:topic.TopicId);
        });
        using var student = await c.Login("student"); using var admin = await c.Login("admin");
        var url = "/Student/Thesis/Preferences/"+ids.Group;
        async Task<ThesisPreferenceDetails> Detail() => await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(ids.Group,new(f.Student,AppRoles.Student)));
        async Task<HttpResponseMessage> Submit() => await Checks.Post(student,url,url,new(){["Version"]=(await Detail()).Version,["FirstTopicId"]=ids.Topic.ToString(),["EnrollmentStatus"]="Enrolled",["CanRegister"]="true",["Gpa"]="4",["AccumulatedCredits"]="999"});
        var studentKey = (f.Student,"Thesis",ids.Round); var peerKey = (f.Peer,"Thesis",ids.Round);
        var accepted = app.Enrollment(f.Peer,"Thesis",ids.Round,f.Department);
        app.UseAcceptedThesisEnrollments=false; app.CourseEnrollments[studentKey]=null; app.CourseEnrollments[peerKey]=null;
        c.That(!(await Detail()).CanSave && (await Detail()).Academic is {GpaPassed:true,CanRegister:false,EnrollmentState:CourseEnrollmentState.Missing},"Passing GPA never substitutes membership in an accepted thesis course list");
        c.That((await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Forged enrollment/GPA/status fields cannot bypass the thesis course list");
        c.That(!await app.ReadAsync(db=>db.ThesisRegistrations.AnyAsync(r=>r.GroupId==ids.Group)),"Missing course enrollment writes no thesis preferences");
        var index=Checks.Decode(await student.GetStringAsync("/Student/Thesis?roundId="+ids.Round));
        c.That(index.Contains("GPA hiện tại") && index.Contains("danh sách học phần") && !index.Contains("nợ môn"),"Student thesis status uses GPA and the official course list without debt verification");
        app.CourseEnrollments[studentKey]=app.Enrollment(f.Student,"Thesis",ids.Round,f.Department);
        c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"One group member missing the course list blocks the entire preference submission");
        foreach (var bad in new[] { accepted with {StudentId=f.Student}, accepted with {Module="Internship"}, accepted with {RoundId=ids.Round+1},
            accepted with {DepartmentId=f.Department+1}, accepted with {StudentCohortCode="OTHER"}, accepted with {ScopeApproved=false},
            accepted with {SourceReference=""}, accepted with {AcceptedByUserId=0}, accepted with {BatchId=0}, accepted with {Version=""},
            accepted with {AcceptedAt=now.AddDays(1)}, accepted with {RegistrationStatus="Withdrawn"} }) {
            app.CourseEnrollments[peerKey]=bad;
            c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Wrong-scope, withdrawn or unaccepted thesis enrollment fails closed");
        }
        app.CourseEnrollments[peerKey]=accepted;
        foreach (var gpa in new decimal?[] {1.99m,null,-1m,4.01m}) {
            await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Peer))!.Gpa=gpa;await db.SaveChangesAsync();return 0;});
            c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Course-list membership never bypasses invalid/low group-member GPA");
        }
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Peer))!.Gpa=2.01m;await db.SaveChangesAsync();return 0;});
        c.That((await Detail()).CanSave,"GPA 2.00/2.01 and accepted course enrollments allow preferences with zero credits");
        var readiness=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Thesis",ids.Round,new(f.Admin,AppRoles.Admin)));
        c.That(readiness.OfficiallyEligible==2 && readiness.EnrolledStudents==2,"Admin distinguishes course-list membership from passing GPA");
        foreach (var filter in new[] {"Below","GpaPassed","Invalid","Enrolled","NotEnrolled","Unavailable","InvalidEnrollment","Withdrawn","Eligible","Ineligible"})
            c.That((await admin.GetAsync($"/Admin/RoundReadiness?module=Thesis&id={ids.Round}&academic={filter}&page=999&search=ST")).StatusCode==HttpStatusCode.OK,"Thesis academic search/filter/paging works: "+filter);
        foreach (var obsolete in new[] {"Debt","Verified","Pending"})
            c.That((await admin.GetAsync($"/Admin/RoundReadiness?module=Thesis&id={ids.Round}&academic={obsolete}")).StatusCode==HttpStatusCode.BadRequest,"Removed verification filters cannot be used: "+obsolete);
        c.That((await student.PostAsync(url,Checks.Form())).StatusCode==HttpStatusCode.BadRequest,"Course-list thesis POST still requires CSRF");
        c.That(Checks.Redirect(await Submit()),"Accepted school course list permits the existing preference POST");
        app.CourseEnrollments[peerKey]=null;
        await app.ReadAsync(async db=>{(await db.ThesisRounds.FindAsync(ids.Round))!.RegistrationEnd=now.UtcDateTime.AddMinutes(-1);await db.SaveChangesAsync();return 0;});
        var matching=await Use<ThesisMatchingService,ThesisMatchingPage>(app,s=>s.PreviewAsync(ids.Round,new(f.Admin,AppRoles.Admin)));
        c.That(matching.Matched==0,"Automatic allocation rechecks course-list membership after preferences were submitted");
        var assignment=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(ids.Group,new(f.Admin,AppRoles.Admin)));
        c.That(!assignment.CanAssign,"Manual approval UI also rechecks every member's current course enrollment");
        try {await Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(ids.Group,new(){Version=assignment.Preferences.Version,RegistrationId=assignment.Preferences.Wishes.Single().Id,SupervisorId=f.Teacher},new(f.Admin,AppRoles.Admin)));c.That(false,"Missing enrollment must block manual approval");}
        catch(ThesisWorkflowException e){c.That(e.Status==422,"Direct manual approval cannot bypass a missing official course enrollment");}
        app.CourseEnrollments.Clear();
    }
}
