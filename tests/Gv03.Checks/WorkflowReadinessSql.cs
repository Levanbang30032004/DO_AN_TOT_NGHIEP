using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task WorkflowReadinessSql(string phase)
    {
        using var fixture=JsonDocument.Parse(File.ReadAllText(Path.Combine(ReadinessFolder,"fixture.json")));
        var student=fixture.RootElement.GetProperty("PendingStudent").GetInt32();var admin=fixture.RootElement.GetProperty("Admin").GetInt32();
        var rounds=new[]{("Internship",fixture.RootElement.GetProperty("InternshipRound").GetInt32()),("Thesis",fixture.RootElement.GetProperty("ThesisRound").GetInt32())};
        using var main=new MainLoginFactory(Directory.GetCurrentDirectory());var connection=new SqlConnectionStringBuilder(main.Connection){InitialCatalog="DO_AN_STAGE1_TEST_STAGE3_20261128"}.ConnectionString;
        using var app=new WorkflowFactory(connection);using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();var notificationCount=await db.Notifications.CountAsync(n=>n.RecipientUserId==student&&n.Title=="Phân công giảng viên hướng dẫn");
        var beforeFile=Path.Combine(ReadinessFolder,"sql-before.json");
        if(phase=="before"){
            if(File.Exists(beforeFile))throw new InvalidOperationException("Keep the existing before evidence; do not overwrite it");
            foreach(var (module,round) in rounds)if(await db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round).Where(e=>e.StudentId==student).Select(e=>e.SupervisorLecturerId).SingleAsync()!=null)throw new InvalidOperationException("Student was already assigned before feedback");
            File.WriteAllText(beforeFile,JsonSerializer.Serialize(new{NotificationCount=notificationCount,StudentUnassignedBothCourses=true,MainEnabled=service.WorkflowReadiness.Mode=="Production"}));
            Console.WriteLine("PASS SQL before: selected Student has no lecturer in either course; notification baseline retained");return;
        }
        using var before=JsonDocument.Parse(File.ReadAllText(beforeFile));var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS READINESS SQL "+label);}
        using var completed=JsonDocument.Parse(File.ReadAllText(Path.Combine(ReadinessFolder,"browser-completed.json")));
        foreach(var item in completed.RootElement.EnumerateArray()){
            var module=item.GetProperty("Module").GetString()!;var round=item.GetProperty("Round").GetInt32();var id=item.GetProperty("Plan").GetGuid();
            var page=await service.PlanAsync(id,admin);var plan=page.Plan;
            Check(plan.Status=="Committed"&&plan.Versions.Count==2&&page.Agreed==2&&page.Requested==0,module+" persisted latest-version agreement and official state");
            var enrollments=await db.CourseEnrollments.AsNoTracking().Include(e=>e.Student).Where(e=>module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round).ToArrayAsync();
            Check(enrollments.Count(e=>e.SupervisorLecturerId!=null)==(module=="Internship"?24:6)&&enrollments.Count(e=>e.Student.Gpa==null&&e.SupervisorLecturerId==null)==3,module+" SQL assigned count and missing GPA are correct");
            foreach(var row in plan.Current.Preview.Rows.Where(r=>r.Error==null))Check(enrollments.Single(e=>e.EnrollmentId==row.EnrollmentId).SupervisorLecturerId==row.LecturerId,module+" SQL enrollment "+row.EnrollmentId+" matches accepted proposal");
            Check(enrollments.Count(e=>e.SupervisorLecturerId!=null&&plan.Current.Preview.Rows.All(r=>r.EnrollmentId!=e.EnrollmentId))==1,module+" fixed official assignment remains outside the new proposal");
            var quotas=await db.RoundLecturerQuotas.AsNoTracking().Where(q=>module=="Internship"?q.InternshipRoundId==round:q.ThesisRoundId==round).ToArrayAsync();
            Check(quotas.All(q=>enrollments.Count(e=>e.SupervisorLecturerId==q.LecturerId)<=q.StudentLimit),module+" real SQL loads stay within all quotas");
            var mine=await service.MineAsync(student,"Student");Check(mine.Any(r=>r.Module==(module=="Internship"?"Thực tập":"Đồ án")&&r.Round==plan.RoundName&&r.Official&&r.LecturerName!=null),module+" Student service exposes only official teacher");
            // Rehearse a crash after SQL commit but before publishing its final file receipt.
            // Copy only synthetic encrypted events into an isolated private directory.
            var restore=Path.Combine(ReadinessFolder,"restore-"+module.ToLowerInvariant());var relative=Path.Combine("plans",module,round.ToString(),id.ToString("N"));var destination=Path.Combine(restore,relative);
            if(Directory.Exists(destination))throw new InvalidOperationException("Recovery evidence exists; do not overwrite it");
            Directory.CreateDirectory(destination);var events=Directory.GetFiles(Path.Combine(WorkflowFactory.Private,relative),"*.evt").Order(StringComparer.Ordinal).ToArray();
            foreach(var file in events.Take(events.Length-1))File.Copy(file,Path.Combine(destination,Path.GetFileName(file)),false);
            using var recoveredApp=new WorkflowFactory(connection,restore);using var recoveredScope=recoveredApp.Services.CreateScope();var recoveredStore=recoveredScope.ServiceProvider.GetRequiredService<SupervisionWorkflowStore>();recoveredStore.AdoptExistingTrialBinding();
            Check(recoveredStore.Read(module,round,id)!.Status=="Committing",module+" restored pre-receipt checkpoint is genuinely incomplete");
            var snapshot=await CaptureExistingAsync(connection);var recovery=recoveredScope.ServiceProvider.GetRequiredService<SupervisionService>();await recovery.RecoverPlanAsync(id,admin);await recovery.RecoverPlanAsync(id,admin);await VerifyExistingAsync(connection,snapshot);
            Check((await recovery.PlanAsync(id,admin)).Plan.Status=="Committed",module+" recovery reconciles exact SQL receipts twice without any SQL or notification replay");
            var binding=Path.Combine(restore,"plans","deployment.dat");var saved=File.ReadAllBytes(binding);var damaged=saved.ToArray();damaged[damaged.Length/2]^=0x20;
            try{File.WriteAllBytes(binding,damaged);Check(await recovery.PendingWorkflowCountAsync(fixture.RootElement.GetProperty("Lecturers")[0].GetInt32())==null&& (await recovery.MineAsync(student,"Student")).Any(r=>r.Round==plan.RoundName&&r.LecturerName!=null),module+" unreadable plan store does not break existing official supervision pages or invent a zero badge");}finally{File.WriteAllBytes(binding,saved);}
        }
        Check(notificationCount==before.RootElement.GetProperty("NotificationCount").GetInt32()+2,"Student receives exactly one new official notification per module");
        var notices=await scope.ServiceProvider.GetRequiredService<NotificationService>().ListAsync(student,["Student"],1,false);
        Check(notices.Rows.Count(n=>n.Title=="Phân công giảng viên hướng dẫn"&&n.Url=="/Student/Supervision")>=2,"actual notification service retains safe Student result links");
        Check(NotificationService.SafeUrl("/Student/Supervision",["Lecturer"])==null&&NotificationService.SafeUrl("/Lecturer/Supervision",["Student"])==null,"notification links retain role boundaries");
        File.WriteAllText(Path.Combine(ReadinessFolder,"sql-after.json"),JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,NotificationDelta=2,RecoverySqlWrites=0,MainEnabled=false},new JsonSerializerOptions{WriteIndented=true}));
    }
}
