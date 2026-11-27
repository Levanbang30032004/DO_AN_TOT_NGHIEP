using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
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
        var now=app.Clock.GetUtcNow();
        var ids=await app.ReadAsync(async db=>{
            var round=new ThesisRound {RoundName="Academic GPA boundary fixture",TermId=1,DepartmentId=f.Department,MaxGroupSize=3,Status="Open",
                TopicProposalEnd=now.UtcDateTime.AddDays(-2),RegistrationStart=now.UtcDateTime.AddDays(-1),RegistrationEnd=now.UtcDateTime.AddDays(4),DefenseDate=DateOnly.FromDateTime(now.UtcDateTime.AddDays(30))};
            db.ThesisRounds.Add(round);await db.SaveChangesAsync();
            var topic=new ThesisTopic {ThesisRound=round,Title="Academic boundary topic",Description="Synthetic",LecturerId=f.Teacher,MaxGroupCount=3,MaxStudentsPerGroup=3,ApprovalStatus="Approved",CreatedAt=now.UtcDateTime};
            var group=new ThesisGroup {ThesisRound=round,GroupName="Academic boundary group",GroupType="Group",Status="Forming",CreatedAt=now.UtcDateTime};
            foreach(var id in new[]{f.Student,f.Peer}){
                var student=(await db.Students.FindAsync(id))!;student.Gpa=2m;student.AccumulatedCredits=0;
                group.ThesisGroupMembers.Add(new(){StudentId=id,ThesisRoundId=round.ThesisRoundId,MemberStatus="Active",MemberRole=id==f.Student?"Leader":"Member",JoinedAt=now.UtcDateTime});
            }
            var classId=await db.Students.Where(s=>s.StudentId==f.Student).Select(s=>s.ClassId).SingleAsync();
            var role=await db.Roles.SingleAsync(r=>r.RoleCode==AppRoles.Student);
            foreach(var item in new[]{("ACA_LOW",(decimal?)1.99m),("ACA_MISSING",(decimal?)null)}) {
                var user=new User {FullName=item.Item1,Email=item.Item1.ToLowerInvariant()+"@example.invalid",IsActive=true,PasswordHash="synthetic-unused-login",CreatedAt=now.UtcDateTime,
                    Student=new Student {StudentCode=item.Item1,ClassId=classId,Gpa=item.Item2,AccumulatedCredits=0}};
                user.UserRoles.Add(new(){Role=role,AssignedAt=now.UtcDateTime});db.Users.Add(user);
            }
            db.ThesisTopics.Add(topic);db.ThesisGroups.Add(group);await db.SaveChangesAsync();return (Round:round.ThesisRoundId,Group:group.GroupId,Topic:topic.TopicId);
        });
        using var studentClient=await c.Login("student");using var admin=await c.Login("admin");
        var url="/Student/Thesis/Preferences/"+ids.Group;
        async Task<ThesisPreferenceDetails> Detail()=>await Use<ThesisRegistrationService,ThesisPreferenceDetails>(app,s=>s.DetailsAsync(ids.Group,new(f.Student,AppRoles.Student)));
        async Task<HttpResponseMessage> Submit()=>await Checks.Post(studentClient,url,url,new(){["Version"]=(await Detail()).Version,["FirstTopicId"]=ids.Topic.ToString(),["HasOutstandingCourses"]="false",["OfficialStatus"]="Eligible",["Gpa"]="4",["AccumulatedCredits"]="999"});
        ThesisAcademicVerification Evidence(int id,bool owes=false)=>new(id,ids.Round,owes,"Synthetic official source",f.Admin,now.AddDays(-1),now.AddDays(7),1,"academic-v1");
        app.UseVerifiedThesisFixtures=false;app.AcademicEvidence.Clear();
        var rule=new ThesisEligibilityPolicy(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()).ForRound(ids.Round);
        foreach(var (gpa,passed) in new (decimal?,bool)[]{(1.99m,false),(2.00m,true),(2.01m,true),(null,false),(-0.01m,false),(4.01m,false),(4m,true)})
            c.That(ThesisEligibility.PassesGpa(gpa)==passed,"GPA boundary is exact for "+(gpa?.ToString()??"null"));
        c.That(!(await Detail()).CanSave && (await Detail()).Academic is {GpaPassed:true,CanRegister:false,DebtStatus:"Chưa xác minh"},"GET distinguishes passing GPA from unverified official eligibility");
        c.That((await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Direct POST and forged GPA/credit/debt/status fields cannot bypass missing evidence");
        c.That(!await app.ReadAsync(db=>db.ThesisRegistrations.AnyAsync(r=>r.GroupId==ids.Group)),"Rejected academic submission writes no preferences");
        var index=Checks.Decode(await studentClient.GetStringAsync("/Student/Thesis?roundId="+ids.Round));
        c.That(index.Contains("GPA hiện tại") && index.Contains("Đạt điều kiện GPA") && index.Contains("Chưa xác minh"),"Student can see personal GPA and academic state without a valid preference form");
        app.AcademicEvidence[f.Student]=Evidence(f.Student);app.AcademicEvidence[f.Peer]=Evidence(f.Peer,true);
        c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"One member with outstanding courses blocks GET and POST for the whole group");
        app.AcademicEvidence[f.Peer]=Evidence(f.Peer);
        foreach(var gpa in new decimal?[]{1.99m,null,-1m,4.01m}){
            await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Peer))!.Gpa=gpa;await db.SaveChangesAsync();return 0;});
            c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Verified no-debt never bypasses invalid/low member GPA");
        }
        await app.ReadAsync(async db=>{(await db.Students.FindAsync(f.Peer))!.Gpa=2.01m;await db.SaveChangesAsync();return 0;});
        foreach(var bad in new[]{Evidence(f.Peer) with {EvidenceReference=""},Evidence(f.Peer) with {VerifiedByUserId=0},Evidence(f.Peer) with {HistoryId=0},Evidence(f.Peer) with {ValidUntil=now},Evidence(f.Peer) with {RoundId=ids.Round+1},Evidence(f.Peer) with {StudentId=f.Student},Evidence(f.Peer) with {Version=""},Evidence(f.Peer) with {VerifiedAt=now.AddDays(1)}}){
            app.AcademicEvidence[f.Peer]=bad;
            c.That(!(await Detail()).CanSave && (await Submit()).StatusCode==HttpStatusCode.UnprocessableEntity,"Incomplete, expired or wrong-scope verification fails closed");
        }
        app.AcademicEvidence[f.Peer]=Evidence(f.Peer);
        c.That((await Detail()).CanSave,"GPA 2.00/2.01 with verified no debt allows registration even with zero accumulated credits");
        var readiness=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Thesis",ids.Round,new(f.Admin,AppRoles.Admin)));
        c.That(readiness.GpaPassed>=2 && readiness.OfficiallyEligible==2,"Admin counts GPA and officially eligible students separately");
        c.That(readiness.BelowGpa>0 && readiness.MissingGpa>0 && readiness.PendingVerification>=2,"Admin exposes low GPA, invalid GPA and waiting evidence as separate counts");
        var low=await Use<RoundReadinessService,RoundReadinessViewModel>(app,s=>s.PreviewAsync("Thesis",ids.Round,new(f.Admin,AppRoles.Admin),"Below"));
        c.That(low.AcademicRows.Any(r=>r.StudentCode=="ACA_LOW") && low.AcademicRows.All(r=>r.Assessment.Gpa is >=0 and <2m),"Admin low-GPA filter lists only the requested student category");
        foreach(var filter in new[]{"Below","GpaPassed","Invalid","Pending","Eligible"})
            c.That((await admin.GetAsync($"/Admin/RoundReadiness?module=Thesis&id={ids.Round}&academic={filter}&page=999")).StatusCode==HttpStatusCode.OK,"Admin academic filter and page clamping work: "+filter);
        c.That(Checks.Redirect(await Submit()),"Valid academic evidence permits pending preferences through the actual POST");
        app.AcademicEvidence[f.Peer]=null;
        await app.ReadAsync(async db=>{(await db.ThesisRounds.FindAsync(ids.Round))!.RegistrationEnd=now.UtcDateTime.AddMinutes(-1);await db.SaveChangesAsync();return 0;});
        var matching=await Use<ThesisMatchingService,ThesisMatchingPage>(app,s=>s.PreviewAsync(ids.Round,new(f.Admin,AppRoles.Admin)));
        c.That(matching.Matched==0,"Automatic allocation cannot approve previously submitted wishes after evidence is removed");
        var assignment=await Use<ThesisAssignmentService,ThesisAssignmentDetails>(app,s=>s.DetailsAsync(ids.Group,new(f.Admin,AppRoles.Admin)));
        c.That(!assignment.CanAssign,"Manual approval UI also checks each member's current academic evidence");
        try { await Use<ThesisAssignmentService,int>(app,s=>s.ApproveAsync(ids.Group,new(){Version=assignment.Preferences.Version,RegistrationId=assignment.Preferences.Wishes.Single().Id,SupervisorId=f.Teacher},new(f.Admin,AppRoles.Admin)));c.That(false,"Unverified manual approval should fail"); }
        catch(ThesisWorkflowException e){c.That(e.Status==422,"Direct manual approval POST/service cannot bypass unverified courses");}
        app.AcademicEvidence.Clear();
    }
}
