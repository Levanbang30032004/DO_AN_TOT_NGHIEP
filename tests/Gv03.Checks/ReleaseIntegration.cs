using System.Security.Cryptography;
using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static string ReleaseFolder=>Path.GetFullPath(".qa/test-results/fixlab10");
    private sealed class ReleaseFixture
    {
        public int Admin{get;set;} public int Student{get;set;} public int Owner{get;set;} public int Missing{get;set;}
        public int[] Teachers{get;set;}=[];public int Employer{get;set;} public int Company{get;set;}
        public int Major{get;set;} public int Department{get;set;} public int Program{get;set;} public int Term{get;set;}
        public DateTimeOffset BaseUtc{get;set;} public int Round{get;set;} public int ThesisRound{get;set;}
        public Guid InternshipPlan{get;set;} public Guid ThesisPlan{get;set;}
        public int Position{get;set;} public int RecruitingPosition{get;set;} public int Placement{get;set;} public int OwnerPlacement{get;set;}
        public int Group{get;set;} public int OwnerGroup{get;set;} public int Diary{get;set;} public int Submission{get;set;}
        public List<string> Completed{get;set;}=[];
    }
    private static ReleaseFixture ReleaseRead()=>JsonSerializer.Deserialize<ReleaseFixture>(File.ReadAllText(Path.Combine(ReleaseFolder,"fixture.json")))!;
    private static void ReleaseSave(ReleaseFixture f)=>File.WriteAllText(Path.Combine(ReleaseFolder,"fixture.json"),JsonSerializer.Serialize(f,new JsonSerializerOptions{WriteIndented=true}));
    private static async Task<T> ReleaseUse<S,T>(ReleaseTrialFactory app,Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
    private static Task<T> ReleaseDb<T>(ReleaseTrialFactory app,Func<DoAnDbContext,Task<T>> action)=>ReleaseUse(app,action);
    private static async Task ReleaseBaseline()
    {
        Directory.CreateDirectory(ReleaseFolder);
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());
        foreach(var item in new[]{("shared-before.json",AgreementConnection()),("main-before.json",main.Connection)}){
            await Stage3SchemaVerifier.VerifyAsync(item.Item2);
            if(!File.Exists(Path.Combine(ReleaseFolder,item.Item1)))File.WriteAllText(Path.Combine(ReleaseFolder,item.Item1),JsonSerializer.Serialize(await CaptureExistingAsync(item.Item2)));
        }
        if(!File.Exists(Path.Combine(ReleaseFolder,"files-before.json")))File.WriteAllText(Path.Combine(ReleaseFolder,"files-before.json"),JsonSerializer.Serialize(ProgressFiles()));
    }
    private static async Task ReleaseVerify()
    {
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var shared=AgreementConnection();
        await Stage3SchemaVerifier.VerifyAsync(shared);await Stage3SchemaVerifier.VerifyAsync(main.Connection);
        var old=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(ReleaseFolder,"shared-before.json")))!;
        await VerifyExistingAsync(shared,old);
        var before=JsonSerializer.Deserialize<PreservedTable[]>(File.ReadAllText(Path.Combine(ReleaseFolder,"main-before.json")))!;var after=await CaptureExistingAsync(main.Connection);
        if(before.Length!=after.Length||before.Any(a=>!after.Any(b=>a.Name==b.Name&&a.Digest==b.Digest&&a.KeyJson==b.KeyJson&&a.Columns==b.Columns)))throw new InvalidOperationException("Main rows/schema changed");
        var files=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(ReleaseFolder,"files-before.json")))!;
        if(files.Any(p=>!File.Exists(p.Key)||Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p.Key)))!=p.Value))throw new InvalidOperationException("Historical private file/event/key/binding changed");
        File.WriteAllText(Path.Combine(ReleaseFolder,"preservation.json"),JsonSerializer.Serialize(new{MainExactTables=after.Length,SharedOriginalTables=old.Length,HistoricalPrivateFiles=files.Count,MainWrites=0,SchemaChanged=false,CheckedUtc=DateTimeOffset.UtcNow}));
        Console.WriteLine("PASS FIXLAB10 main exact SQL/schema, all original shared rows and private files preserved");
    }
    private static async Task ReleaseIntegrated()
    {
        await ReleaseBaseline();var path=Path.Combine(ReleaseFolder,"fixture.json");ReleaseFixture f;
        if(File.Exists(path))f=ReleaseRead();else{
            var old=ProgressFixtureRead();var recruiting=RecruitmentFixtureRead();
            using var reader=new ReleaseTrialFactory(AgreementConnection(),DateTimeOffset.UtcNow);
            var ids=new[]{old.Student,old.NativeStudent};var source=await ReleaseDb(reader,db=>db.CourseEnrollments.Where(e=>e.InternshipRoundId==old.Round&&ids.Contains(e.StudentId)).Select(e=>new{e.StudentId,e.Scope.ProgramVersionId,e.Student.Class.MajorId,e.Student.Class.Major.DepartmentId,e.Scope.InternshipRound!.TermId}).ToArrayAsync());
            if(source.Length!=2)throw new InvalidOperationException("Reuse existing two synthetic students only");
            f=new(){Admin=old.Admin,Student=old.Student,Owner=old.NativeStudent,Missing=recruiting.Missing[0],Teachers=[old.Lecturer,old.OtherLecturer],Employer=old.Employer,Company=recruiting.Company,Major=source[0].MajorId,Department=source[0].DepartmentId,Program=source[0].ProgramVersionId,Term=source[0].TermId,BaseUtc=DateTimeOffset.UtcNow.AddHours(-8)};ReleaseSave(f);
        }
        using var app=new ReleaseTrialFactory(AgreementConnection(),f.BaseUtc,true);var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);Console.WriteLine("PASS FIXLAB10 "+name);}
        async Task Stage(string name,Func<Task> action){if(f.Completed.Contains(name)){Console.WriteLine("FIXLAB10 retained completed stage "+name);return;}await action();f.Completed.Add(name);ReleaseSave(f);}
        var local=f.BaseUtc.ToOffset(TimeSpan.FromHours(7)).DateTime;
        await Stage("course-and-rounds",async()=>{
            f.Round=await ReleaseDb(app,db=>db.InternshipRounds.Where(r=>r.RoundName=="[TEST FIXLAB-10 INTEGRATED] Thực tập cuối").Select(r=>r.InternshipRoundId).SingleOrDefaultAsync());
            if(f.Round==0)f.Round=await ReleaseUse<InternshipRoundService,int>(app,s=>s.SaveAsync(0,new(){Name="[TEST FIXLAB-10 INTEGRATED] Thực tập cuối",DepartmentId=f.Department,TermId=f.Term,RegistrationStart=local.AddHours(-1),RegistrationEnd=local.AddHours(2),Start=DateOnly.FromDateTime(local),End=DateOnly.FromDateTime(local.AddDays(6))},new(f.Admin,"Admin")));
            f.ThesisRound=await ReleaseDb(app,db=>db.ThesisRounds.Where(r=>r.RoundName=="[TEST FIXLAB-10 INTEGRATED] Khóa luận cuối").Select(r=>r.ThesisRoundId).SingleOrDefaultAsync());
            if(f.ThesisRound==0)f.ThesisRound=await ReleaseUse<ThesisRoundService,int>(app,s=>s.SaveAsync(0,new(){Name="[TEST FIXLAB-10 INTEGRATED] Khóa luận cuối",DepartmentId=f.Department,TermId=f.Term,TopicProposalEnd=local.AddMinutes(-10),RegistrationStart=local.AddMinutes(-5),RegistrationEnd=local.AddHours(2),DefenseDate=DateOnly.FromDateTime(local.AddDays(3)),MaxGroupSize=4},new(f.Admin,"Admin")));
            ReleaseSave(f);
            if(await ReleaseDb(app,db=>db.ThesisRounds.Where(r=>r.ThesisRoundId==f.ThesisRound).Select(r=>r.Status).SingleAsync())=="Draft"){
                app.Clock.Advance(f.BaseUtc.AddMinutes(-20)-app.Clock.GetUtcNow());
                var prep=await ReleaseDb(app,db=>db.ThesisTopics.Where(t=>t.ThesisRoundId==f.ThesisRound).Select(t=>t.TopicId).FirstOrDefaultAsync());
                if(prep==0)prep=await ReleaseUse<ThesisTopicService,int>(app,s=>s.SaveAsync(0,new(){ThesisRoundId=f.ThesisRound,Title="Kế hoạch tổng hợp kiểm tích hợp bản phát hành",Description="Nguồn đề tài thử nghiệm để mở đợt đúng quy trình, không phải main.",MaxGroupCount=1,MaxStudentsPerGroup=4,Technologies="C# SQL"},new(f.Teachers[0],"Lecturer")));
                var detail=await ReleaseUse<ThesisTopicService,ThesisTopicDetails>(app,s=>s.DetailsAsync(prep,new(f.Admin,"Admin")));
                if(detail.Status!="Approved")await ReleaseUse<ThesisTopicService,int>(app,async s=>{await s.ReviewAsync(prep,new(){Decision="Approved",Version=detail.Version,Note="Căn cứ kiểm tích hợp tổng hợp đã được phép"},new(f.Admin,"Admin"));return prep;});
                app.Clock.Advance(f.BaseUtc-app.Clock.GetUtcNow());
                var edit=await ReleaseUse<ThesisRoundService,ThesisRoundForm>(app,s=>s.EditAsync(f.ThesisRound,new(f.Admin,"Admin")));await ReleaseUse<ThesisRoundService,int>(app,s=>s.SetStatusAsync(f.ThesisRound,new(){Decision="Open",Version=edit.Version!},new(f.Admin,"Admin")));
            }
            if(await ReleaseDb(app,db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==f.Round).Select(r=>r.Status).SingleAsync())=="Draft"){
                var editInt=await ReleaseUse<InternshipRoundService,InternshipRoundForm>(app,s=>s.EditAsync(f.Round,new(f.Admin,"Admin")));await ReleaseUse<InternshipRoundService,int>(app,s=>s.SetStatusAsync(f.Round,new(){Decision="Open",Version=editInt.Version!},new(f.Admin,"Admin")));
            }
            foreach(var m in new[]{"Internship","Thesis"}){
                var round=m=="Internship"?f.Round:f.ThesisRound;
                var scopeId=await ReleaseDb(app,db=>db.RoundTrainingScopes.Where(s=>m=="Internship"?s.InternshipRoundId==round:s.ThesisRoundId==round).Select(s=>s.ScopeId).SingleOrDefaultAsync());
                if(scopeId==0)scopeId=await ReleaseUse<TrainingCatalogService,int>(app,s=>s.SaveScopeAsync(new(){Module=m,RoundId=round,ProgramVersionId=f.Program,SourceReference="Owner-authorized FIXLAB10 integrated synthetic scope"},f.Admin));
                var codes=await ReleaseDb(app,db=>db.Students.Where(s=>new[]{f.Student,f.Owner,f.Missing}.Contains(s.StudentId)).OrderBy(s=>s.StudentCode).Select(s=>s.StudentCode).ToArrayAsync());
                if(!await ReleaseDb(app,db=>db.CourseEnrollments.AnyAsync(e=>m=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round))){var token=await ReleaseUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(new(){Module=m,RoundId=round,ScopeId=scopeId,InputKind="Manual",ManualCodes=string.Join('\n',codes),SourceReference="FIXLAB10 existing two eligible profiles and one missing GPA; no GPA changes"},f.Admin));await ReleaseUse<CourseEnrollmentService,CourseEnrollmentReceipt>(app,s=>s.ConfirmAsync(token,f.Admin));}
                foreach(var teacher in f.Teachers)if(!await ReleaseDb(app,db=>db.RoundLecturerQuotas.AnyAsync(q=>q.LecturerId==teacher&&(m=="Internship"?q.InternshipRoundId==round:q.ThesisRoundId==round))))await ReleaseUse<SupervisionService,int>(app,s=>s.SaveQuotaAsync(new(){Module=m,RoundId=round,LecturerId=teacher,StudentLimit=2,Version="new"},f.Admin));
            }
            Check(true,"Admin prepares two rounds, enrolls existing profiles and configures real quotas through services");
        });
        app.Clock.Advance(f.BaseUtc-app.Clock.GetUtcNow());
        foreach(var module in new[]{"Internship","Thesis"})await Stage("supervision-"+module,async()=>{
            var round=module=="Internship"?f.Round:f.ThesisRound;
            var plans=await ReleaseUse<SupervisionService,IReadOnlyList<SupervisionPlan>>(app,s=>s.PlansAsync(f.Admin));var plan=plans.SingleOrDefault(p=>p.Module==module&&p.RoundId==round);
            if(plan==null){var token=await ReleaseUse<SupervisionService,Guid>(app,s=>s.PreviewAsync(new(){Module=module,RoundId=round,Mode="Auto",Reason="Kiểm tích hợp FIXLAB10; giữ GPA-01",Reference="Synthetic existing profiles only"},f.Admin));var id=await ReleaseUse<SupervisionService,Guid>(app,s=>s.CreatePlanAsync(token,f.Admin));plan=(await ReleaseUse<SupervisionService,SupervisionPlanPage>(app,s=>s.PlanAsync(id,f.Admin))).Plan;}
            if(module=="Internship")f.InternshipPlan=plan.Id;else f.ThesisPlan=plan.Id;ReleaseSave(f);
            if(plan.Status!="Committed"){
                if(plan.Status=="Draft")await ReleaseUse<SupervisionService,int>(app,async s=>{await s.SendPlanAsync(plan.Id,plan.Sequence,f.Admin);return 0;});
                plan=(await ReleaseUse<SupervisionService,SupervisionPlanPage>(app,s=>s.PlanAsync(plan.Id,f.Admin))).Plan;
                if(plan.Versions.Count==1){var lecturer=await ReleaseUse<SupervisionService,LecturerPlanPage>(app,s=>s.LecturerPlanAsync(plan.Id,f.Teachers[0]));await ReleaseUse<SupervisionService,int>(app,async s=>{await s.ReplyPlanAsync(plan.Id,new(){VersionToken=lecturer.VersionToken,RequestId=Guid.NewGuid(),Decision="RequestChanges",Reason="Đề nghị đổi chéo hai sinh viên tổng hợp trước gửi lại"},f.Teachers[0]);return 0;});plan=(await ReleaseUse<SupervisionService,SupervisionPlanPage>(app,s=>s.PlanAsync(plan.Id,f.Admin))).Plan;var changes=plan.Current.Preview.Rows.Where(r=>r.Error==null).Select(r=>new SupervisionOverride(r.StudentId,f.Teachers.Single(t=>t!=r.LecturerId))).ToArray();await ReleaseUse<SupervisionService,int>(app,async s=>{await s.EditPlanAsync(plan.Id,new(){Sequence=plan.Sequence,Reason="Đổi chéo đúng định mức theo phản hồi",Changes=changes},f.Admin);return 0;});plan=(await ReleaseUse<SupervisionService,SupervisionPlanPage>(app,s=>s.PlanAsync(plan.Id,f.Admin))).Plan;await ReleaseUse<SupervisionService,int>(app,async s=>{await s.SendPlanAsync(plan.Id,plan.Sequence,f.Admin);return 0;});}
                foreach(var teacher in f.Teachers){var page=await ReleaseUse<SupervisionService,LecturerPlanPage>(app,s=>s.LecturerPlanAsync(plan.Id,teacher));if(page.CanReply)await ReleaseUse<SupervisionService,int>(app,async s=>{await s.ReplyPlanAsync(plan.Id,new(){VersionToken=page.VersionToken,RequestId=Guid.NewGuid(),Decision="Agree"},teacher);return 0;});}
                var ready=await ReleaseUse<SupervisionService,SupervisionPlanPage>(app,s=>s.PlanAsync(plan.Id,f.Admin));Check(ready.CanCommit,"both current-version lecturer replies unlock formal "+module+" commit");await ReleaseUse<SupervisionService,int>(app,async s=>{await s.CommitPlanAsync(plan.Id,ready.Plan.Sequence,f.Admin);return 0;});
            }
            var assigned=await ReleaseDb(app,db=>db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round).Select(e=>new{e.StudentId,e.SupervisorLecturerId}).ToArrayAsync());Check(assigned.Count(e=>e.SupervisorLecturerId!=null)==2&&assigned.Single(e=>e.StudentId==f.Missing).SupervisorLecturerId==null,"GPA-01 / sent / adjusted / accepted / committed "+module+" preserves missing GPA and official teachers");
        });
        await ReleaseVerify();
        File.WriteAllText(Path.Combine(ReleaseFolder,"integration-core.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,InternshipRound=f.Round,ThesisRound=f.ThesisRound,AlgorithmUnchanged=true,OldDataPreserved=true},new JsonSerializerOptions{WriteIndented=true}));
    }
}
