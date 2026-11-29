using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Gv04Checks;

internal static partial class Entry
{
    private static async Task Browser()
    {
        using var app=App(SharedConnection());
        var f=await app.ReadAsync(async db=>{
            var dept=await db.Departments.Where(d=>d.DepartmentCode.StartsWith("G4")).OrderByDescending(d=>d.DepartmentId).FirstAsync();
            var tag=dept.DepartmentCode;
            var round=await db.InternshipRounds.Where(r=>r.DepartmentId==dept.DepartmentId).Select(r=>r.InternshipRoundId).SingleAsync();
            var company=await db.Companies.Where(c=>c.CompanyName==tag+" Partner B").Select(c=>c.CompanyId).SingleAsync();
            var position=await db.InternshipPositions.Where(p=>p.CompanyId==company).Select(p=>p.PositionId).SingleAsync();
            var student=await db.Students.Where(s=>s.StudentCode==tag+"s4").Select(s=>s.StudentId).SingleAsync();
            return new{Tag=tag,Round=round,Company=company,Position=position,Student=student};
        });
        Console.WriteLine("GV04_BROWSER_FIXTURE "+JsonSerializer.Serialize(f));
        await GradingChecks.BrowserHost.Run(app);
    }
}
