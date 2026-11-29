using System.Text.Json;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;

namespace Gv03Checks;

internal static partial class Entry
{
    private static async Task Browser()
    {
        var connection=Environment.GetEnvironmentVariable("GV03_SQL_TEST_CONNECTION")??throw new InvalidOperationException("Shared connection required.");
        if(new SqlConnectionStringBuilder(connection).InitialCatalog!="DO_AN_STAGE1_TEST_STAGE3_20261128")throw new InvalidOperationException("Shared synthetic database only.");
        using var app=new TestApp(connection){UseStage3Sql=true};app.AdditionalConfiguration["Stage3:Enabled"]="true";
        app.AdditionalConfiguration["Supervision:DraftDirectory"]=Path.Combine(app.TempRoot,"supervision");
        // Reuse the scoped rows from the successful native checks; do not reset or seed.
        var f=await app.ReadAsync(async db=>{
            var dept=await db.Departments.Where(d=>d.DepartmentCode.StartsWith("GV3")).OrderByDescending(d=>d.DepartmentId).FirstAsync();
            var tag=dept.DepartmentCode;
            var admin=await db.Users.Where(u=>u.Email==tag+"admin@example.invalid").Select(u=>u.UserId).SingleAsync();
            var teachers=await db.Lecturers.Where(l=>l.DepartmentId==dept.DepartmentId).Include(l=>l.LecturerNavigation).OrderBy(l=>l.LecturerCode).ToArrayAsync();
            var students=await db.Students.Where(s=>s.Class.Major.DepartmentId==dept.DepartmentId).OrderBy(s=>s.StudentCode).ToArrayAsync();
            var course=tag+" · học phần trình diễn tổng hợp";
            if(!await db.RoundLecturerQuotas.AnyAsync(q=>q.DemoCourseReference==course)){
                foreach(var t in teachers)db.RoundLecturerQuotas.Add(new(){DemoCourseReference=course,DemoDepartmentId=dept.DepartmentId,LecturerId=t.LecturerId,StudentLimit=20,UpdatedByUserId=admin,UpdatedAt=DateTime.UtcNow});await db.SaveChangesAsync();
            }
            return new{Tag=tag,Course=course,Admin=admin,Teachers=teachers,Students=students};
        });
        using(var scope=app.Services.CreateScope()){
            var rows=f.Students.Select((s,i)=>new SchoolSupervisionRow(s.StudentId,f.Teachers[i%f.Teachers.Length].LecturerId,f.Teachers[i%f.Teachers.Length].LecturerNavigation.FullName,i==0?"Reserved":"Unverified",null,i<4?"School":"DemoAuto")).ToArray();
            scope.ServiceProvider.GetRequiredService<SupervisionDraftStore>().Save(new("synthetic-source",DateTime.UtcNow,rows,f.Course,20,["Internship","Thesis"]));
        }
        Console.WriteLine("GV03_BROWSER_FIXTURE "+JsonSerializer.Serialize(new{f.Tag,f.Course,LecturerId=f.Teachers[0].LecturerId,Rows=f.Students.Length}));
        await GradingChecks.BrowserHost.Run(app);
    }
}
