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
    private static async Task<int> WorkflowPrepareThesis(string name="[TEST FIXLAB-03 READINESS THESIS]")
    {
        Directory.CreateDirectory(ReadinessFolder);using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        await Stage3SchemaVerifier.VerifyAsync(connection);var preserved=await CaptureExistingAsync(connection);
        using var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(WorkflowFactory.Folder,"setup-private");
        async Task<T> Use<S,T>(Func<S,Task<T>> action)where S:notnull{using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
        var native=JsonSerializer.Deserialize<WorkflowFixture>(File.ReadAllText(Path.Combine(WorkflowFactory.Folder,"browser-fixture.json")))!;
        var sample=await app.ReadAsync(async db=>await db.CourseEnrollments.Where(e=>e.InternshipRoundId==214).Include(e=>e.Student).ThenInclude(s=>s.Class).ThenInclude(c=>c.Major).Include(e=>e.Scope).OrderBy(e=>e.Student.StudentCode).ToArrayAsync());
        var chosen=sample.Where(e=>SupervisionBalancer.ValidGpa(e.Student.Gpa)).Take(6).Concat(sample.Where(e=>e.Student.Gpa==null)).ToArray();var first=chosen[0];
        var term=await app.ReadAsync(db=>db.InternshipRounds.Where(r=>r.InternshipRoundId==214).Select(r=>r.TermId).SingleAsync());
        var round=await app.ReadAsync(db=>db.ThesisRounds.Where(r=>r.RoundName==name).Select(r=>(int?)r.ThesisRoundId).SingleOrDefaultAsync());
        if(round==null){app.Clock.Advance(TimeSpan.FromHours(-3));var local=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime;
            round=await Use<ThesisRoundService,int>(s=>s.SaveAsync(0,new(){Name=name,TermId=term,DepartmentId=first.Student.Class.Major.DepartmentId,MaxGroupSize=4,TopicProposalEnd=local.AddHours(-2),RegistrationStart=local.AddHours(-1),RegistrationEnd=local.AddDays(5),DefenseDate=DateOnly.FromDateTime(local.AddDays(30))},new(native.Admin,"Admin")));
            var topic=await Use<ThesisTopicService,int>(s=>s.SaveAsync(0,new(){ThesisRoundId=round.Value,Title="Nghiên cứu quy trình phân công và phản hồi có phiên bản",Description="Đề tài tổng hợp kiểm điều kiện mở đợt khóa luận cho kiểm thử workflow; không phải đề tài main.",MaxGroupCount=2,MaxStudentsPerGroup=4,Technologies="ASP.NET Core"},new(native.Lecturers[0],"Lecturer")));
            using(var scope=app.Services.CreateScope()){var topics=scope.ServiceProvider.GetRequiredService<ThesisTopicService>();var details=await topics.DetailsAsync(topic,new(native.Admin,"Admin"));await topics.ReviewAsync(topic,new(){Decision="Approved",Version=details.Version,Note="Synthetic readiness fixture"},new(native.Admin,"Admin"));}
            app.Clock.Advance(TimeSpan.FromHours(3));
            var edit=await Use<ThesisRoundService,ThesisRoundForm>(s=>s.EditAsync(round.Value,new(native.Admin,"Admin")));await Use<ThesisRoundService,int>(s=>s.SetStatusAsync(round.Value,new(){Decision="Open",Version=edit.Version!},new(native.Admin,"Admin")));
        }
        var id=round.Value;var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.ThesisRoundId==id&&s.ProgramVersionId==first.Scope.ProgramVersionId).Select(s=>(int?)s.ScopeId).SingleOrDefaultAsync());
        scopeId??=await Use<TrainingCatalogService,int>(s=>s.SaveScopeAsync(new(){Module="Thesis",RoundId=id,ProgramVersionId=first.Scope.ProgramVersionId,SourceReference="Owner-authorized FIXLAB-03 readiness trial"},native.Admin));
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==id))){var token=await Use<CourseEnrollmentPreparationService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=id,ScopeId=scopeId.Value,InputKind="Manual",ManualCodes=string.Join('\n',chosen.Select(e=>e.Student.StudentCode)),SourceReference="Synthetic existing profiles only; approved workflow trial"},native.Admin));await Use<CourseEnrollmentService,CourseEnrollmentReceipt>(s=>s.ConfirmAsync(token,native.Admin));}
        foreach(var teacher in native.Lecturers){if(!await app.ReadAsync(db=>db.RoundLecturerQuotas.AnyAsync(q=>q.ThesisRoundId==id&&q.LecturerId==teacher)))await Use<SupervisionService,int>(s=>s.SaveQuotaAsync(new(){Module="Thesis",RoundId=id,LecturerId=teacher,StudentLimit=4,Version="new"},native.Admin));}
        if(!await app.ReadAsync(db=>db.CourseEnrollments.AnyAsync(e=>e.ThesisRoundId==id&&e.SupervisorLecturerId!=null))){var token=await Use<SupervisionService,Guid>(s=>s.PreviewAsync(new(){Module="Thesis",RoundId=id,Mode="Manual",StudentIds=[first.StudentId],LecturerId=native.Lecturers[0],Reason="Preserve fixed synthetic assignment",Reference="Readiness test"},native.Admin));await Use<SupervisionService,int>(s=>s.ConfirmAsync(token,native.Admin,false));}
        var pending=chosen.First(e=>e.StudentId!=first.StudentId&&SupervisionBalancer.ValidGpa(e.Student.Gpa));
        if(name=="[TEST FIXLAB-03 READINESS THESIS]")
            File.WriteAllText(Path.Combine(ReadinessFolder,"fixture.json"),JsonSerializer.Serialize(new{InternshipRound=214,InternshipPlan="bdc6aaba-9557-45aa-943b-e4637e4da0b8",ThesisRound=id,PendingStudent=pending.StudentId,PendingCode=pending.Student.StudentCode,Admin=native.Admin,Lecturers=native.Lecturers},new JsonSerializerOptions{WriteIndented=true}));
        await VerifyExistingAsync(connection,preserved);Console.WriteLine("PASS readiness thesis fixture prepared via services; original rows preserved; no main writes");
        return id;
    }
}
