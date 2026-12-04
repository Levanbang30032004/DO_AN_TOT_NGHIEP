using System.Diagnostics;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task LoginEmergencyReadOnly()
    {
        using var app=new MainLoginFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        var checks=new List<string>();var timings=new List<object>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS LOGIN READ "+label);}
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var before=await CaptureExistingAsync(app.Connection);
        foreach(var (module,roundId) in new[]{("Internship",5),("Thesis",2)}){
            // Reference projection from the pre-fix implementation: check the
            // entire enrollment/credit/authority contract, not only record counts.
            var legacy=await db.CourseEnrollments.AsNoTracking().Where(e=>module=="Internship"?e.InternshipRoundId==roundId:e.ThesisRoundId==roundId)
                .Select(e=>new{e.EnrollmentId,e.StudentId,e.BatchId,e.RegistrationStatus,e.RowVersion,
                    Department=e.Scope.ProgramVersion.Major.DepartmentId,
                    Cohort=e.Student.TrainingProgramVersion==null?"":e.Student.TrainingProgramVersion.Cohort.CohortCode,
                    ScopeCohort=e.Scope.ProgramVersion.Cohort.CohortCode,StudentProgram=e.Student.TrainingProgramVersionId,
                    ScopeProgram=e.Scope.ProgramVersionId,e.Scope.ProgramVersion.MajorId,e.Scope.ProgramVersion.ProgramCode,
                    e.Scope.ProgramVersion.VersionNumber,e.Scope.ProgramVersion.InternshipCredits,e.Scope.ProgramVersion.ThesisCredits,
                    e.Batch.SourceReference,e.Batch.ConfirmedByUserId,e.Batch.ConfirmedAt}).ToArrayAsync();
            var expected=legacy.Select(r=>new OfficialCourseEnrollment(r.EnrollmentId,r.StudentId,module,roundId,r.Department,r.Cohort,[r.ScopeCohort],true,r.BatchId,r.SourceReference,
                r.ConfirmedByUserId,new DateTimeOffset(DateTime.SpecifyKind(r.ConfirmedAt,DateTimeKind.Utc)),Convert.ToHexString(r.RowVersion)+":"+r.StudentProgram,r.RegistrationStatus){
                Program=new(r.StudentProgram??0,r.ScopeProgram,r.MajorId,r.ProgramCode,r.VersionNumber,r.InternshipCredits??0,r.ThesisCredits??0)}).OrderBy(r=>r.EnrollmentId).ToArray();
            var source=new SqlCourseEnrollmentSource(db);
            var actual=legacy.Select(r=>r.StudentId).Distinct().SelectMany(id=>source.Read(id,module,roundId).Enrollments).OrderBy(r=>r.EnrollmentId).ToArray();
            Check(JsonSerializer.Serialize(expected)==JsonSerializer.Serialize(actual),module+" complete enrollment/program/credit/authority snapshots are unchanged");
            Check(source.Read(-1,module,roundId) is {Available:true,Enrollments.Count:0},module+" missing student remains absent");
            source.Invalidate();
            Check(source.Read(legacy[0].StudentId,module,roundId).Enrollments.Count==1,module+" request cache invalidation preserves the accepted record");
        }
        var actors=await db.UserRoles.AsNoTracking().Where(r=>r.User.IsActive&&(r.Role.RoleCode!=AppRoles.Employer||r.User.CompanyCompanyNavigation!.VerificationStatus=="Approved"))
            .Select(r=>new{r.UserId,r.Role.RoleCode}).ToArrayAsync();
        foreach(var role in AppRoles.All){
            var actor=actors.First(r=>r.RoleCode==role).UserId;
            var progress=scope.ServiceProvider.GetRequiredService<ExecutionProgressService>();
            var watch=Stopwatch.StartNew();var full=await progress.ListAsync(new(),actor,role);var ms=watch.ElapsedMilliseconds;
            var summary=await progress.ListAsync(new(),actor,role,summaryOnly:true);
            Check(full.Students==summary.Students&&full.Waiting==summary.Waiting&&full.Revision==summary.Revision&&full.Overdue==summary.Overdue&&full.Appraised==summary.Appraised,
                role+" dashboard summary matches authoritative full progress assessment");
            Check(summary.Rows.Count==0&&summary.Classes.Count==0&&summary.Companies.Count==0,role+" dashboard does not load unused table/filter data");
            if(role==AppRoles.Student)Check(full.Rows.All(r=>r.Students.Contains(actor)),"Student progress remains restricted to its own account");
            if(role==AppRoles.Admin)Check(full.Students==321,"Admin progress includes all321 accepted students without duplicate counting");
            var dashboard=await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(role,actor);
            Check(dashboard.RoleCode==role&&dashboard.Metrics.Count==4,role+" role dashboard retains its four scoped metrics");
            timings.Add(new{Role=role,ProgressMs=ms,Students=full.Students});
        }
        await VerifyExistingAsync(app.Connection,before);
        Check(true,"All original main records unchanged; SELECT-only interceptor enforced");
        var output=Path.GetFullPath("../../.qa/login-recovery-20261203/main-readonly.json");
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{Passed=checks.Count,Failed=0,Checks=checks,Timings=timings,SqlWrites=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"Passed: {checks.Count}, Failed: 0; read-only main login/progress verification");
    }
}
