using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using Microsoft.EntityFrameworkCore;
using Stage1Checks;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task CoursePicker(TestApp app,Fixture f)
    {
        var round=await app.ReadAsync(db=>db.ThesisGroupMembers.Where(m=>m.GroupMemberId==f.FirstMember).Select(m=>m.ThesisRoundId).SingleAsync());
        var setup=await app.ReadAsync(async db=>new {
            Scope=await db.RoundTrainingScopes.Where(s=>s.ThesisRoundId==round&&s.ProgramVersionId==db.Students.Where(st=>st.StudentId==f.First).Select(st=>st.TrainingProgramVersionId).First()).Select(s=>new{s.ScopeId,s.ProgramVersionId}).SingleAsync(),
            Before=new[]{await db.Students.CountAsync(),await db.CourseEnrollments.CountAsync(),await db.RoundTrainingScopes.CountAsync(),await db.CourseEnrollmentBatches.CountAsync()}
        });
        var expected=await app.ReadAsync(db=>db.Students.Where(s=>s.TrainingProgramVersionId==setup.Scope.ProgramVersionId).Select(s=>s.StudentId).OrderBy(id=>id).ToArrayAsync());
        Task<ExistingStudentPage> Read(ExistingStudentFilter filter,int actor,int scope,int round)=>BulkUse<CourseEnrollmentPreparationService,ExistingStudentPage>(app,s=>s.CandidatesAsync(filter,1,actor,"Thesis",round,scope));
        var page=await Read(new(),f.Admin,setup.Scope.ScopeId,round);
        Check(page.Total==expected.Length&&page.Rows.All(s=>s.ProgramId==setup.Scope.ProgramVersionId),"Candidate count and rows are bound to the selected scope's exact program ID");
        var empty=new CourseEnrollmentPreparationForm{Module="Thesis",RoundId=round};
        await BulkUse<CourseEnrollmentPreparationService,int>(app,async s=>{await s.PopulateAsync(empty,f.Admin);return 0;});
        Check(empty.Candidates!.Total==0,"No selected scope displays no unscoped students");
        CourseEnrollmentPreparationForm Form()=>new(){Module="Thesis",RoundId=round,ScopeId=setup.Scope.ScopeId,InputKind="Existing",SourceReference="Synthetic scoped picker verification; preview only",Selection=new(){AllMatching=true}};
        var token=await BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(Form(),f.Admin));
        var preview=await BulkUse<CourseEnrollmentPreparationService,CoursePreparationPage>(app,s=>s.PageAsync(token,f.Admin,null,null,1));
        Check(preview.Snapshot.SelectedStudentIds.OrderBy(id=>id).SequenceEqual(expected),"Select all resolves every matching program student across all pages");
        var lowGpa=await app.ReadAsync(db=>db.Students.Where(s=>s.TrainingProgramVersionId==setup.Scope.ProgramVersionId&&(s.Gpa==null||s.Gpa<2||s.Gpa>4)).Select(s=>s.StudentId).ToArrayAsync());
        Check(lowGpa.All(id=>preview.Snapshot.SelectedStudentIds.Contains(id)),"GPA failures are retained in the scoped preview without granting participation");
        var exclude=Form();exclude.Selection.ExcludedIds=[expected[0]];
        var excluded=await BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(exclude,f.Admin));
        Check((await BulkUse<CourseEnrollmentPreparationService,CoursePreparationPage>(app,s=>s.PageAsync(excluded,f.Admin,null,null,1))).Snapshot.SelectedStudentIds.Length==expected.Length-1,"Select all exclusions remain bound to the selected program");
        var outside=await app.ReadAsync(db=>db.Students.Where(s=>s.TrainingProgramVersionId!=setup.Scope.ProgramVersionId).Select(s=>s.StudentId).FirstAsync());
        var tampered=Form();tampered.Selection=new(){StudentIds=[outside]};
        await BulkReject(()=>BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(tampered,f.Admin)),"Explicit IDs cannot bypass the scope restriction");
        await BulkReject(()=>Read(new(),f.Admin,setup.Scope.ScopeId,int.MaxValue),"Unknown round cannot query candidates");
        await BulkReject(()=>Read(new(),f.Admin,int.MaxValue,round),"Unknown scope cannot query all students");
        foreach(var actor in new[]{f.First,f.Teacher,f.Employer})await BulkReject(()=>Read(new(),actor,setup.Scope.ScopeId,round),"Non-Admin cannot query scoped candidates");
        var filtered=await Read(new(){ClassId=page.Rows[0].ClassId},f.Admin,setup.Scope.ScopeId,round);
        Check(filtered.Rows.All(s=>s.ClassId==page.Rows[0].ClassId&&s.ProgramId==setup.Scope.ProgramVersionId),"Student filters intersect the trusted program restriction");
        var after=await app.ReadAsync(async db=>new[]{await db.Students.CountAsync(),await db.CourseEnrollments.CountAsync(),await db.RoundTrainingScopes.CountAsync(),await db.CourseEnrollmentBatches.CountAsync()});
        Check(setup.Before.SequenceEqual(after),"Scoped lookup and previews do not write academic data");
    }
}
