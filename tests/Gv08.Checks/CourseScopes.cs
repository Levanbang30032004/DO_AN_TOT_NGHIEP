using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;
using System.Text.Json;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task CourseScopes(TestApp app,Fixture f)
    {
        var data=await app.ReadAsync(async db=>new {
            Round=await db.ThesisGroupMembers.Where(m=>m.GroupMemberId==f.FirstMember).Select(m=>m.ThesisRoundId).SingleAsync(),
            Empty=await db.ThesisRounds.Where(r=>!db.RoundTrainingScopes.Any(s=>s.ThesisRoundId==r.ThesisRoundId)).OrderBy(r=>r.ThesisRoundId).Select(r=>r.ThesisRoundId).FirstAsync(),
            Internship=await db.RoundTrainingScopes.Where(s=>s.InternshipRoundId!=null&&s.ProgramVersion.Status=="Approved"&&s.ProgramVersion.Cohort.IsActive).OrderBy(s=>s.ScopeId).Select(s=>s.InternshipRoundId!.Value).FirstAsync(),
            StudentCode=await db.Students.Where(s=>s.StudentId==f.First).Select(s=>s.StudentCode).SingleAsync(),
            Before=new[]{await db.Students.CountAsync(),await db.CourseEnrollments.CountAsync(),await db.RoundTrainingScopes.CountAsync(),await db.CourseEnrollmentBatches.CountAsync()}
        });
        async Task<IReadOnlyList<TrainingChoice>> Read(string module,int round,int actor)=>await BulkUse<CourseEnrollmentPreparationService,IReadOnlyList<TrainingChoice>>(app,s=>s.ScopesAsync(module,round,actor));
        var expected=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.ThesisRoundId==data.Round&&s.ProgramVersion.Status=="Approved"&&s.ProgramVersion.Cohort.IsActive).OrderBy(s=>s.ScopeId).Select(s=>s.ScopeId).ToArrayAsync());
        var valid=await Read("Thesis",data.Round,f.Admin);
        Check(valid.Count>0&&valid.Select(s=>s.Id).SequenceEqual(expected),"Scope options contain only the selected thesis round");
        Check(valid.All(s=>s.Name.StartsWith("#"+s.Id+" · ")),"Scope labels include their unique ID");
        var form=new CourseEnrollmentPreparationForm{Module="Thesis",RoundId=data.Round};
        await BulkUse<CourseEnrollmentPreparationService,int>(app,async s=>{await s.PopulateAsync(form,f.Admin);return 0;});
        Check(form.Scopes.Select(s=>s.Id).SequenceEqual(expected),"Server-rendered scope choices match the selected round");
        form.RoundId=0;
        await BulkUse<CourseEnrollmentPreparationService,int>(app,async s=>{await s.PopulateAsync(form,f.Admin);return 0;});
        Check(form.Scopes.Count==0,"No round selection clears old scope options");
        Check((await Read("Thesis",data.Empty,f.Admin)).Count==0,"A round without approved scopes cannot borrow another round's options");
        var internship=await Read("Internship",data.Internship,f.Admin);
        Check(internship.Count>0&&!internship.Any(s=>valid.Any(t=>t.Id==s.Id)),"Internship and thesis scope choices remain independent");
        foreach(var actor in new[]{f.First,f.Teacher,f.Employer})await BulkReject(()=>Read("Thesis",data.Round,actor),"Non-Admin cannot retrieve scope choices");
        await BulkReject(()=>Read("Thesis",int.MaxValue,f.Admin),"Unknown round rejected instead of returning all scopes");
        await BulkReject(()=>Read("Other",data.Round,f.Admin),"Unknown module rejected");
        var stale=new CourseEnrollmentPreparationForm {Module="Thesis",RoundId=data.Empty,ScopeId=valid[0].Id,InputKind="Existing",SourceReference="Synthetic scope selection verification only",Selection=new(){StudentIds=[f.First]}};
        try{await BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(stale,f.Admin));throw new Exception("Expected wrong-round scope rejection");}
        catch(InternshipRuleException e){Check(e.Status==422&&e.Message.Contains("#"+data.Empty)&&e.Message.Contains("#"+valid[0].Id),"Server still rejects stale/tampered scope IDs with an explicit round/scope explanation");}
        var after=await app.ReadAsync(async db=>new[]{await db.Students.CountAsync(),await db.CourseEnrollments.CountAsync(),await db.RoundTrainingScopes.CountAsync(),await db.CourseEnrollmentBatches.CountAsync()});
        Check(data.Before.SequenceEqual(after),"Scope lookup/invalid preview creates no academic data or batches");
        var directory=".qa/test-results/course-scope-options-20261202";Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory,"fixture.json"),JsonSerializer.Serialize(new{data.Round,EmptyRound=data.Empty,InternshipRound=data.Internship,data.StudentCode,ValidScope=valid[0].Id}));
    }
}
