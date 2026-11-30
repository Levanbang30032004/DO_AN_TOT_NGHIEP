using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;
namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task Boundaries(TestApp app,Fixture f)
    {
        var current=await Use(app,s=>s.DetailsAsync(f.Admin,f.First));var program=current.Result.Source!.Program.Id;
        var originalCulture=System.Globalization.CultureInfo.CurrentCulture;
        try{
            foreach(var culture in new[]{"en-US","vi-VN"}){
                System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo(culture);
                Check((await Use(app,s=>s.StudentAsync(f.First,f.First))).PublishedScore==current.Result.PublishedScore,"published snapshot remains valid under "+culture);
            }
        }finally{System.Globalization.CultureInfo.CurrentCulture=originalCulture;}
        foreach(var field in new[]{"missing-credits","changed-credits","draft-program"}){
            using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();await using var tx=await db.Database.BeginTransactionAsync();
            var p=(await db.TrainingProgramVersions.FindAsync(program))!;
            if(field=="missing-credits")p.InternshipCredits=null;else if(field=="changed-credits")p.ThesisCredits=5;else p.Status="Draft";
            var rejected=false;
            try{await db.SaveChangesAsync();}catch(DbUpdateException){rejected=true;}
            await tx.RollbackAsync();Check(rejected,"native history guards prevent "+field+" from corrupting a confirmed source");
        }
        // Verify several real confirmed programs/cohorts, rather than assuming
        // one global credit pair. The arithmetic checks also cover equal credits.
        var programs=await app.ReadAsync(db=>db.TrainingProgramVersions.AsNoTracking().Where(p=>p.Status=="Approved"&&p.InternshipCredits>0&&p.ThesisCredits>0).Select(p=>new{p.ProgramVersionId,p.CohortId,p.InternshipCredits,p.ThesisCredits}).ToArrayAsync());
        Check(programs.Select(p=>p.ProgramVersionId).Distinct().Count()>1&&programs.Select(p=>p.CohortId).Distinct().Count()>1,"shared fixture contains distinct confirmed cohorts and program versions");
        Check(programs.Select(p=>CombinedResultService.Calculate(8,6,p.InternshipCredits,p.ThesisCredits)).Distinct().Count()>1,"different confirmed program credits produce different aggregate values");
        var archive=current.History.First(h=>h.Action=="Công bố");var saved=await Use(app,s=>s.ArchiveAsync(f.Admin,archive.Id));
        Check(saved.Source.Final==archive.Score&&saved.Source.Program.Id==program,"historical receipt retains its complete credit/source snapshot");
        await Reject(()=>Use(app,s=>s.ArchiveAsync(f.First,archive.Id)),"Student cannot open Admin archive receipts");
        await Reject(()=>Use(app,s=>s.ArchiveAsync(f.Employer,archive.Id)),"Employer cannot open Admin archive receipts");
        var foreign=await app.ReadAsync(db=>db.AuditLogs.Where(l=>l.EntityName=="FinalResultPublication").Select(l=>l.LogId).FirstAsync());
        await Reject(()=>Use(app,s=>s.ArchiveAsync(f.Admin,foreign)),"course receipt cannot be interpreted as combined receipt");
        var checks=new Checks(app);var email=await app.ReadAsync(db=>db.Users.Where(u=>u.UserId==f.Admin).Select(u=>u.Email).SingleAsync());using var admin=await checks.Login(email);
        Check((await admin.GetAsync("/Admin/CombinedResults/Receipt/"+archive.Id)).IsSuccessStatusCode,"historical combined receipt Razor renders");
    }
}
