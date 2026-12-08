using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string AgreementFolder=>Path.GetFullPath(".qa/test-results/fixlab04");
    private sealed record AgreementFixture(int Round,int Admin,int Lecturer,int OtherLecturer,int Student,int NativeStudent,int OtherStudent,int MissingStudent,DateTimeOffset BusinessUtc,int? NativeGroup=null,int? OwnerRound=null);
    private static string AgreementConnection(){using var main=new MainLoginFactory(Directory.GetCurrentDirectory());return new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;}
    private static TestApp AgreementApp(string connection,DateTimeOffset? now=null)
    {
        if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Only approved shared SQL is permitted");
        var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Supervision:Workflow:Enabled"]="false";
        app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(AgreementFolder,"source-private");
        app.AdditionalConfiguration["Thesis:FileDirectory"]=Path.Combine(AgreementFolder,"thesis-files");
        if(now!=null)app.Clock.Advance(now.Value-app.Clock.GetUtcNow());return app;
    }
    private static AgreementFixture ReadAgreementFixture()=>JsonSerializer.Deserialize<AgreementFixture>(File.ReadAllText(Path.Combine(AgreementFolder,"fixture.json")))!;
    private static void SaveAgreementFixture(AgreementFixture fixture)=>File.WriteAllText(Path.Combine(AgreementFolder,"fixture.json"),JsonSerializer.Serialize(fixture,new JsonSerializerOptions{WriteIndented=true}));
    private static async Task AgreementNative()
    {
        Directory.CreateDirectory(AgreementFolder);var connection=AgreementConnection();await Stage3SchemaVerifier.VerifyAsync(connection);
        var baseline=Path.Combine(AgreementFolder,"existing-before.json");var preserved=File.Exists(baseline)?JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(baseline))!:await CaptureExistingAsync(connection);
        if(!File.Exists(baseline))File.WriteAllText(baseline,JsonSerializer.Serialize(preserved));
        if(File.Exists(Path.Combine(AgreementFolder,"native.json")))throw new InvalidOperationException("Native evidence exists; do not repeat an already completed suite");
        using var app=AgreementApp(connection);async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        var prior=JsonSerializer.Deserialize<WorkflowFixture>(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-fixture.json")))!;
        var source=await app.ReadAsync(db=>db.CourseEnrollments.AsNoTracking().Include(e=>e.Student).ThenInclude(s=>s.Class).ThenInclude(c=>c.Major).Include(e=>e.Scope).Where(e=>e.InternshipRoundId==214).OrderBy(e=>e.Student.StudentCode).ToArrayAsync());
        var first=source[0];var admin=prior.Admin;var term=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==214).Select(r=>r.TermId).SingleAsync());
        const string name="[TEST FIXLAB-04 TOPIC AFTER SUPERVISION]";var round=await app.ReadAsync(db=>db.ThesisRounds.Where(r=>r.RoundName==name).Select(r=>(int?)r.ThesisRoundId).SingleOrDefaultAsync());
        if(round==null){var local=app.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;round=await Use<ThesisRoundService,int>(s=>s.SaveAsync(0,new(){Name=name,DepartmentId=first.Student.Class.Major.DepartmentId,TermId=term,MaxGroupSize=4,TopicProposalEnd=local.AddHours(-2),RegistrationStart=local.AddHours(-1),RegistrationEnd=local.AddDays(2),DefenseDate=DateOnly.FromDateTime(local.AddDays(30))},new(admin,"Admin")));}
        var r=round.Value;var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.ThesisRoundId==r).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());
        scopeId??=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Thesis",RoundId=r,ProgramVersionId=first.Scope.ProgramVersionId,SourceReference="Owner-authorized FIXLAB-04 synthetic trial"},admin));
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==r))){var token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=r,ScopeId=scopeId.Value,InputKind="Manual",ManualCodes=string.Join('\n',source.Select(e=>e.Student.StudentCode)),SourceReference="Existing synthetic profiles reused for FIXLAB-04"},admin));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,admin));}
        var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS FIXLAB04 "+label);}
        if(await app.ReadAsync(db=>db.ThesisRounds.Where(x=>x.ThesisRoundId==r).Select(x=>x.Status).SingleAsync())=="Draft"){var form=await Use<ThesisRoundService,ThesisRoundForm>(s=>s.EditAsync(r,new(admin,"Admin")));await Use<ThesisRoundService,int>(s=>s.SetStatusAsync(r,new(){Decision="Open",Version=form.Version!},new(admin,"Admin")));}
        Check(!await app.ReadAsync(db=>db.ThesisTopics.AnyAsync(t=>t.ThesisRoundId==r)),"accepted course opens a round before topics, without a bootstrap topic or bypassing the schedule");
        var student=source.First(e=>e.Student.StudentCode=="D261202SV002").StudentId;
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==r&&e.SupervisorLecturerId!=null))){var before=await Use<ThesisAgreementService,ThesisAgreementPage>(s=>s.ListAsync(new(student,"Student"),r,null,null,null,1));Check(before.Rows.Single().State=="AwaitingSupervisor","Student sees an accepted course but no teacher before official assignment");}
        foreach(var teacher in prior.Lecturers)if(!await app.ReadAsync(db=>db.RoundLecturerQuotas.AnyAsync(q=>q.ThesisRoundId==r&&q.LecturerId==teacher)))await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Thesis",RoundId=r,LecturerId=teacher,StudentLimit=14,Version="new"},admin));
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==r&&e.SupervisorLecturerId!=null))){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=r,Mode="Auto",Reference="FIXLAB-04 synthetic setup",Reason="Official supervisors precede topics"},admin));await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,admin,false));}
        var enrollments=await app.ReadAsync(db=>db.CourseEnrollments.AsNoTracking().Include(e=>e.Student).Where(e=>e.ThesisRoundId==r).ToArrayAsync());var teacherId=enrollments.Single(e=>e.StudentId==student).SupervisorLecturerId!.Value;var otherTeacher=prior.Lecturers.Single(id=>id!=teacherId);
        var nativeStudent=enrollments.First(e=>e.StudentId!=student&&e.SupervisorLecturerId==teacherId).StudentId;var otherStudent=enrollments.First(e=>e.SupervisorLecturerId==otherTeacher).StudentId;var missing=enrollments.First(e=>e.Student.Gpa==null).StudentId;
        var fixture=new AgreementFixture(r,admin,teacherId,otherTeacher,student,nativeStudent,otherStudent,missing,app.Clock.GetUtcNow());SaveAgreementFixture(fixture);
        var firstPage=await Use<ThesisAgreementService,ThesisAgreementPage>(s=>s.ListAsync(new(admin,"Admin"),r,null,null,null,1));Check(firstPage.Participants==27&&firstPage.Assigned==24&&firstPage.Official==0&&firstPage.Rows.Count==20&&firstPage.Pages==2,"Admin counts real enrollments, protects missing GPA and paginates 27 students");
        var lecturerPage=await Use<ThesisAgreementService,ThesisAgreementPage>(s=>s.ListAsync(new(teacherId,"Lecturer"),r,null,null,null,1));Check(lecturerPage.Rows.All(e=>e.SupervisorId==teacherId)&&lecturerPage.Participants==12,"Lecturer roster contains only official assigned students");
        var existingGroup=await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.StudentId==nativeStudent&&m.ThesisRoundId==r&&m.MemberStatus=="Active").Select(m=>(int?)m.GroupId).SingleOrDefaultAsync());
        var group=existingGroup??await Use<ThesisGroupService,int>(s=>s.CreateAsync(new(){RoundId=r,Name="[FIXLAB04 NATIVE]",GroupType="Group"},nativeStudent));SaveAgreementFixture(fixture with{NativeGroup=group});
        async Task Reject(Func<Task> action,int status,string label){try{await action();throw new InvalidOperationException("Expected rejection: "+label);}catch(ThesisWorkflowException e){Check(e.Status==status,label);}catch(ThesisGroupRuleException e){Check(e.Status==status,label);}catch(ThesisTopicRuleException e){Check(e.Status==status,label);}}
        var details=await Use<ThesisGroupService,ThesisGroupDetails>(s=>s.DetailsAsync(group,nativeStudent));var otherCode=enrollments.Single(e=>e.StudentId==otherStudent).Student.StudentCode;
        await Reject(()=>Use<ThesisGroupService,int>(s=>s.InviteAsync(group,new(){StudentCode=otherCode,Version=details.Version},nativeStudent)),409,"cross-supervisor invitation rejected before SQL mutation");
        await Reject(()=>Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(otherTeacher,"Lecturer"))),404,"another lecturer cannot read a supervised group");
        var page=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(teacherId,"Lecturer")));var proposal=new ThesisAgreementForm{Version=page.Version,Title="[FIXLAB04 NATIVE] Quản lý tiến độ nhóm",Description="Mục tiêu và nội dung tổng hợp để kiểm nghiệp vụ sau phân công.",Technologies="ASP.NET Core"};
        await Reject(()=>Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposal,new(student,"Student"))),403,"Student cannot record or confirm a topic as Lecturer");
        await Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposal,new(teacherId,"Lecturer")));
        await Reject(()=>Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposal,new(teacherId,"Lecturer"))),409,"stale/double topic submission does not create duplicate registrations");
        var recorded=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(admin,"Admin")));Check(recorded.CanReview&&!recorded.Official&&recorded.SupervisorId==teacherId,"recorded topic is Pending, linked to the correct group and preserves official teacher");
        var preferences=await Use<ThesisRegistrationService,ThesisPreferenceDetails>(s=>s.DetailsAsync(group,new(nativeStudent,"Student")));Check(!preferences.CanSave,"old preference screen does not overwrite a lecturer-recorded topic");
        var topic=await Use<ThesisTopicService,ThesisTopicDetails>(s=>s.DetailsAsync(recorded.TopicId!.Value,new(admin,"Admin")));
        await Use<ThesisTopicService,bool>(async s=>{await s.ReviewAsync(topic.Id,new(){Version=topic.Version,Decision="Rejected",Note="Bổ sung mục tiêu đo lường."},new(admin,"Admin"));return true;});
        var revise=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(teacherId,"Lecturer")));Check(revise.CanRecord&&revise.Note!=null,"rejected content exposes the real reason and can be revised before deadline");
        proposal.Version=revise.Version;proposal.Description+=" Có mục tiêu đo lường rõ ràng.";await Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposal,new(teacherId,"Lecturer")));
        topic=await Use<ThesisTopicService,ThesisTopicDetails>(s=>s.DetailsAsync(topic.Id,new(admin,"Admin")));await Use<ThesisTopicService,bool>(async s=>{await s.ReviewAsync(topic.Id,new(){Version=topic.Version,Decision="Approved",Note="Nội dung đạt yêu cầu."},new(admin,"Admin"));return true;});
        page=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(admin,"Admin")));Check(!page.CanFinalize&&!page.Official,"content approval cannot finalize a topic before registration ends");
        var originalClock=app.Clock.GetUtcNow();app.Clock.Advance(TimeSpan.FromDays(3));page=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(admin,"Admin")));Check(page.CanFinalize,"Admin can finalize accepted content only after deadline");
        using(var scope=app.Services.CreateScope()){await scope.ServiceProvider.GetRequiredService<ThesisAgreementService>().FinalizeAsync(group,new(){Version=page.Version},new(admin,"Admin"),scope.ServiceProvider.GetRequiredService<ThesisAssignmentService>());}
        page=await Use<ThesisAgreementService,ThesisAgreementDetails>(s=>s.DetailsAsync(group,new(admin,"Admin")));Check(page.Official&&!page.CanRecord&&!page.CanFinalize,"official topic is locked and persists in existing SQL tables");
        await Reject(()=>Use<ThesisTopicService,int>(s=>s.SaveForGroupAsync(group,proposal,new(teacherId,"Lecturer"))),409,"official topic cannot be replaced or edited");
        app.Clock.Advance(originalClock-app.Clock.GetUtcNow());
        if(!await app.ReadAsync(db=>db.ThesisMilestones.AnyAsync(m=>m.ThesisRoundId==r))){
            for(var i=1;i<=2;i++){var milestones=await Use<ThesisMilestoneService,ThesisMilestonePage>(s=>s.ListAsync(r,new(admin,"Admin")));await Use<ThesisMilestoneService,int>(s=>s.SaveAsync(r,0,new(){Version=milestones.Version,Name=i==1?"Tiến độ 1 · FIXLAB-04":"Báo cáo cuối · FIXLAB-04",Description="Mốc kiểm thử tổng hợp, không áp dụng main",Order=i,DueDate=app.Clock.GetUtcNow().AddDays(i==1?6:10).ToOffset(TimeSpan.FromHours(7)).DateTime},new(admin,"Admin")));}
        }
        Check(await app.ReadAsync(db=>db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==r&&e.SupervisorLecturerId!=null))==24,"topic flow never changes official enrollment assignments");
        await VerifyExistingAsync(connection,preserved);File.WriteAllText(Path.Combine(AgreementFolder,"native.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,ExistingRowsPreserved=true,SchemaUnchanged=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}
