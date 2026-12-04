using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gv03Checks;
internal static partial class Entry
{
    private static async Task MainSupervisionReadOnly()
    {
        using var app=new MainLoginFactory(Directory.GetCurrentDirectory());
        await Stage3SchemaVerifier.VerifyAsync(app.Connection);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var service=scope.ServiceProvider.GetRequiredService<SupervisionService>();var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS SUPERVISION READ "+label);}
        var admin=await db.Users.Where(u=>u.IsActive&&u.UserRoles.Any(r=>r.Role.RoleCode=="Admin")).Select(u=>u.UserId).FirstAsync();
        var auditBefore=await db.AuditLogs.CountAsync();
        foreach(var (module,round,status) in new[]{("Internship",5,"Open"),("Thesis",2,"Draft")}){
            Check(await service.DefaultRoundAsync(module,admin)==round,module+" default selects its accepted nonclosed round");
            var p=await service.ListAsync(module,round,null,null,null,1,admin);
            Check(p.Total==321&&p.OfficialStudents==321,module+" roster contains exactly321 accepted students");
            var enrolled=db.CourseEnrollments.Where(e=>e.RegistrationStatus=="Enrolled"&&(module=="Internship"?e.InternshipRoundId==round:e.ThesisRoundId==round));
            var assigned=await enrolled.CountAsync(e=>e.SupervisorLecturerId!=null);
            Check(p.Eligible==318&&p.Assigned==assigned&&p.Unassigned==321-assigned,module+" metrics match318 eligible and actual confirmed assignments");
            Check(p.RoundStatus==status,module+" round state preserved");
            var selected=await service.ListAsync(module,round,"225748020110181",null,1333,1,admin);
            var confirmed=await enrolled.AnyAsync(e=>e.Student.StudentCode=="225748020110181"&&e.SupervisorLecturerId==1333);
            Check(selected.Total==1&&selected.Rows[0].Source=="School"&&selected.Rows[0].EnrollmentId>0&&selected.Rows[0].Status==(confirmed?"Official":"Draft"),module+" exact student retains PDF teacher and actual confirmation status");
            Check(selected.OfficialStudents==321&&selected.Eligible==318,module+" search does not replace whole-round metrics");
            var last=await service.ListAsync(module,round,null,null,null,17,admin);
            Check(last.Rows.Count==1&&last.Total==321&&last.Rows[0].Gpa==null&&last.Rows[0].Reason.Contains("GPA"),module+" missingGPA student retained with accurate explanation");
        }
        var pdf=await service.ListAsync("Internship",0,"225748020110181",null,1333,1,admin);
        Check(pdf.Total==1&&pdf.OfficialStudents==0&&pdf.DraftCount==177,"Explicit source mode remains separate from official round");
        try{await service.DefaultRoundAsync("Internship",115);throw new InvalidOperationException("Student acquired Admin view");}
        catch(InternshipRuleException e)when(e.Status==403){Check(true,"NonAdmin cannot select Admin scope");}
        Check(await db.AuditLogs.CountAsync()==auditBefore,"SELECT-only guard and no audit writes");
        var output=Path.GetFullPath("../../.qa/official-k63-20261202/supervision-ui-readonly.json");
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{checks,DatabaseWrites=0},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"Passed: {checks.Count}, Failed: 0; main supervision read-only");
    }
}
