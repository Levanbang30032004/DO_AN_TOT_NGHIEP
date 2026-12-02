using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stage1Checks;
using System.Text.Json;

namespace Gv08Checks;
internal static partial class Entry
{
    private static async Task<T> BulkUse<S,T>(TestApp app,Func<S,Task<T>> action)where S:notnull
    {using var scope=app.Services.CreateScope();return await action(scope.ServiceProvider.GetRequiredService<S>());}
    private static async Task BulkReject(Func<Task> action,string label)
    {try{await action();}catch(InternshipRuleException){Check(true,label);return;}throw new Exception(label);}
    private static async Task BulkStudents(TestApp app,Fixture f)
    {
        const string reference="Synthetic verification: existing shared student fixture, explicit program/roster authority";
        var info=await app.ReadAsync(async db=>new {
            Student=await db.Students.AsNoTracking().Where(s=>s.StudentId==f.First).Select(s=>new{s.ClassId,s.Class.CohortYear,s.TrainingProgramVersionId}).SingleAsync(),
            Admin2=await db.Users.Where(u=>u.Email==f.Tag+"admin2@example.invalid").Select(u=>u.UserId).SingleAsync(),
            Round=await db.ThesisGroupMembers.Where(m=>m.GroupMemberId==f.FirstMember).Select(m=>m.ThesisRoundId).SingleAsync(),
            Counts=new[]{await db.Users.CountAsync(),await db.Students.CountAsync(),await db.ThesisGroups.CountAsync(),await db.TrainingProgramVersions.CountAsync(),await db.RoundTrainingScopes.CountAsync()}
        });
        var program=info.Student.TrainingProgramVersionId!.Value;
        var filter=new ExistingStudentFilter{ClassId=info.Student.ClassId,MappingStatus="Unmapped"};
        var candidates=await BulkUse<TrainingCatalogService,ExistingStudentPage>(app,s=>s.MappingCandidatesAsync(filter,1,f.Admin));
        Check(candidates.Total>=2,"Reuse existing unmapped synthetic students without resetting fixtures or creating academic data");
        var ids=candidates.Rows.Take(2).Select(s=>s.Id).ToArray();
        var before=await app.ReadAsync(async db=>await db.Students.AsNoTracking().Where(s=>ids.Contains(s.StudentId)).Select(s=>new{s.StudentId,s.Gpa,s.AccumulatedCredits,s.ClassId}).OrderBy(s=>s.StudentId).ToArrayAsync());
        BulkTrainingMappingForm Form(int[] selected)=>new(){ProgramVersionId=program,SourceReference=reference,Selection=new(){StudentIds=selected}};
        var allPage=await BulkUse<TrainingCatalogService,ExistingStudentPage>(app,s=>s.MappingCandidatesAsync(new(),1,f.Admin));
        var all=Form([]);all.Selection.AllMatching=true;
        var allToken=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(all,f.Admin));
        var allPreview=await BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(allToken,f.Admin));
        Check(allPreview.Rows.Count==allPage.Total&&allPreview.Rows.Count>20,"Select all resolves the entire filter across pages, not the first page");
        Check(!allPreview.CanConfirm&&allPreview.Rows.Any(r=>r.Error!=null),"Mixed cohorts/majors and conflicting programs are shown before any write");
        all.Selection.ExcludedIds=[ids[0]];
        var excludedToken=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(all,f.Admin));
        Check((await BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(excludedToken,f.Admin))).Rows.Count==allPage.Total-1,"Select all supports excluding a student on another page");
        await BulkReject(()=>BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(allToken,f.Admin)),"New preview invalidates the previous mapping preview");
        foreach(var actor in new[]{f.First,f.Teacher,f.Employer})await BulkReject(()=>BulkUse<TrainingCatalogService,ExistingStudentPage>(app,s=>s.MappingCandidatesAsync(new(),1,actor)),"Non-Admin cannot query bulk student candidates");
        var bad=Form(ids);bad.Selection.Filter.ClassId=int.MaxValue;
        await BulkReject(()=>BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(bad,f.Admin)),"Explicit IDs outside the posted filter are rejected");
        bad=Form(ids);bad.SourceReference=" ";await BulkReject(()=>BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(bad,f.Admin)),"Mapping requires a real entered reference");
        var a=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(Form(ids),f.Admin));
        var b=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(Form(ids),info.Admin2));
        await BulkReject(()=>BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(b,f.Admin)),"Preview token is bound to its Admin");
        await BulkReject(()=>BulkUse<TrainingCatalogService,int>(app,s=>s.ConfirmBulkMappingAsync(b,false,info.Admin2)),"Server requires explicit mapping confirmation");
        Check(await BulkUse<TrainingCatalogService,int>(app,s=>s.ConfirmBulkMappingAsync(b,true,info.Admin2))==2,"Explicitly confirmed bulk mapping saves exactly the two selected unmapped fixture students");
        await BulkReject(()=>BulkUse<TrainingCatalogService,int>(app,s=>s.ConfirmBulkMappingAsync(a,true,f.Admin)),"Concurrent mapping invalidates an older preview instead of overwriting");
        await BulkReject(()=>BulkUse<TrainingCatalogService,int>(app,s=>s.ConfirmBulkMappingAsync(b,true,info.Admin2)),"Mapping confirmation cannot be replayed");
        var keptToken=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(Form(ids),f.Admin));
        var kept=await BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(keptToken,f.Admin));
        Check(kept.Rows.All(r=>r.KeepExisting)&&!kept.CanConfirm,"Existing matching mappings are retained and never rewritten automatically");
        var scopeId=await app.ReadAsync(db=>db.RoundTrainingScopes.Where(s=>s.ProgramVersionId==program&&s.ThesisRoundId==info.Round).Select(s=>s.ScopeId).SingleAsync());
        CourseEnrollmentPreparationForm Enroll(int id)=>new(){Module="Thesis",RoundId=info.Round,ScopeId=scopeId,InputKind="Existing",SourceReference=reference,Selection=new(){StudentIds=[id]}};
        var source=await BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(Enroll(ids[0]),f.Admin));
        var page=await BulkUse<CourseEnrollmentPreparationService,CoursePreparationPage>(app,s=>s.PageAsync(source,f.Admin,null,null,1));
        Check(page.Snapshot.CanConfirm&&page.Snapshot.Rows.Count==1&&page.Snapshot.SelectedStudentIds.SequenceEqual([ids[0]]),"Existing-student roster uses the official validator and frozen selection");
        Check(page.Snapshot.Rows.Any(r=>!r.Validation.GpaPassed),"Low or missing GPA remains in the official source roster without being fabricated");
        await BulkReject(()=>BulkUse<CourseEnrollmentPreparationService,CoursePreparationPage>(app,s=>s.PageAsync(source,f.Teacher,null,null,1)),"Official preview is restricted to the creating Admin");
        var receipt=await BulkUse<CourseEnrollmentService,CourseEnrollmentReceipt>(app,s=>s.ConfirmAsync(source,f.Admin));
        var saved=await app.ReadAsync(async db=>new{
            Batch=await db.CourseEnrollmentBatches.AsNoTracking().SingleAsync(x=>x.BatchId==receipt.BatchId),
            Entry=await db.CourseEnrollments.AsNoTracking().SingleAsync(x=>x.BatchId==receipt.BatchId),
            Log=await db.AuditLogs.Where(l=>l.ActionType=="Stage3.CourseListAccepted"&&l.EntityId==receipt.BatchId.ToString()).Select(l=>l.DetailDescription).SingleAsync()
        });
        Check(saved.Entry.StudentId==ids[0]&&saved.Entry.ThesisRoundId==info.Round&&saved.Entry.InternshipRoundId==null,"Internship and thesis registrations remain independent");
        Check(saved.Batch.InputKind=="Manual"&&saved.Log!.Contains("Existing"),"Existing schema input codes are preserved and actual selection origin is audited");
        await BulkReject(()=>BulkUse<CourseEnrollmentService,CourseEnrollmentReceipt>(app,s=>s.ConfirmAsync(source,f.Admin)),"Roster confirmation cannot be replayed");
        var duplicate=await BulkUse<CourseEnrollmentPreparationService,Guid>(app,s=>s.PreviewAsync(Enroll(ids[0]),f.Admin));
        Check(!(await BulkUse<CourseEnrollmentPreparationService,CoursePreparationPage>(app,s=>s.PageAsync(duplicate,f.Admin,null,null,1))).Snapshot.CanConfirm,"Already registered students are not overwritten or reactivated");
        var after=await app.ReadAsync(async db=>await db.Students.AsNoTracking().Where(s=>ids.Contains(s.StudentId)).Select(s=>new{s.StudentId,s.Gpa,s.AccumulatedCredits,s.ClassId}).OrderBy(s=>s.StudentId).ToArrayAsync());
        Check(JsonSerializer.Serialize(before)==JsonSerializer.Serialize(after),"Bulk operations preserve GPA, accumulated credits and class data");
        var counts=await app.ReadAsync(async db=>new[]{await db.Users.CountAsync(),await db.Students.CountAsync(),await db.ThesisGroups.CountAsync(),await db.TrainingProgramVersions.CountAsync(),await db.RoundTrainingScopes.CountAsync()});
        Check(info.Counts.SequenceEqual(counts),"No accounts, students, groups, programs or scopes are created or deleted");
        var expires=await BulkUse<TrainingCatalogService,Guid>(app,s=>s.PreviewBulkMappingAsync(Form(ids),f.Admin));app.Clock.Advance(TimeSpan.FromMinutes(16));
        await BulkReject(()=>BulkUse<TrainingCatalogService,BulkMappingPreview>(app,s=>s.BulkMappingPreviewAsync(expires,f.Admin)),"Mapping preview expires after 15 minutes");
        Directory.CreateDirectory(".qa/test-results/bulk-students-20261202");
        File.WriteAllText(".qa/test-results/bulk-students-20261202/selection.json",JsonSerializer.Serialize(new{program,scopeId,info.Round,info.Student.ClassId,SelectedIds=ids,StudentCodes=candidates.Rows.Take(2).Select(s=>s.Code).ToArray(),receipt.BatchId}));
    }
}
