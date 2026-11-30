using System.Text.Json;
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
    private static async Task Mutation(TestApp app,Func<DoAnDbContext,Task> change,Func<CombinedResultService,Task> assertion)
    {
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        await using var tx=await db.Database.BeginTransactionAsync();await change(db);await db.SaveChangesAsync();
        try{await assertion(scope.ServiceProvider.GetRequiredService<CombinedResultService>());}finally{await tx.RollbackAsync();}
    }
    private static async Task Mutations(TestApp app,Fixture f,CombinedSelection selection,CombinedPreview preview)
    {
        await Mutation(app,async db=>{var student=(await db.Students.FindAsync(f.First))!;student.Gpa=1.5m;student.AccumulatedCredits=0;},async s=>{
            Check((await s.StudentAsync(f.First,f.First)).PublishedScore==preview.Result.Source!.Final,"current GPA and accumulated credits do not revoke historical published courses");
        });
        await Mutation(app,async db=>{var student=(await db.Students.FindAsync(f.First))!;student.TrainingProgramVersionId=null;},async s=>{
            var row=await s.StudentAsync(f.First,f.First);Check(row.PublishedScore==preview.Result.Source!.Final&&row.Source!.Program.Id==preview.Result.Source.Program.Id,"current mapping never substitutes for the historic program");
        });
        foreach(var module in new[]{"Internship","Thesis"}){
            var id=module=="Internship"?selection.PlacementId:selection.GroupMemberId;
            await Mutation(app,db=>{db.AuditLogs.Add(new(){ActorUserId=f.Admin,EntityName="FinalResultPublication",EntityId=module+":"+id,ActionType="Result.Withdrawn.v1",DetailDescription="{}",CreatedAt=DateTime.UtcNow});return Task.CompletedTask;},async s=>{
                var row=await s.StudentAsync(f.First,f.First);Check(row.PublishedScore==null&&row.Source==null,"withdrawn "+module+" source invalidates combined display");
            });
        }
        await Mutation(app,db=>{db.AuditLogs.Add(new(){ActorUserId=f.Admin,EntityName="FinalResultPublication",EntityId="Internship:"+selection.PlacementId,ActionType="Result.Preview.v1",DetailDescription="{}",CreatedAt=DateTime.UtcNow});return Task.CompletedTask;},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore==null,"a stored score without the current official publication is insufficient"));
        await Mutation(app,async db=>{(await db.InternshipPlacements.FindAsync(selection.PlacementId))!.FinalScore=null;},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore==null,"missing internship is never converted to zero"));
        await Mutation(app,async db=>{(await db.ThesisGroupMembers.FindAsync(selection.GroupMemberId))!.FinalIndividualScore=null;},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore==null,"missing thesis is never converted to zero"));
        await Mutation(app,async db=>{(await db.InternshipPlacements.FindAsync(selection.PlacementId))!.FinalScore=1;},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore==null,"changed stored score cannot replace the publication receipt"));
        await Mutation(app,async db=>{(await db.CourseEnrollments.FindAsync(selection.InternshipEnrollmentId))!.RegistrationStatus="Withdrawn";},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore==null,"withdrawn official registration invalidates combination"));
        // Different old and new confirmed versions exist in the shared fixture;
        // a source from another round/program must be explicitly rejected.
        var other=await app.ReadAsync(db=>db.CourseEnrollments.Where(e=>e.StudentId==f.First&&e.InternshipRoundId!=null&&e.EnrollmentId!=selection.InternshipEnrollmentId).OrderBy(e=>e.EnrollmentId).Select(e=>e.EnrollmentId).FirstAsync());
        await Mutation(app,db=>{db.AuditLogs.Add(new(){ActorUserId=f.Admin,EntityName=CombinedResultService.Entity,EntityId=f.First.ToString(),ActionType="GV08.Withdrawn.v1",DetailDescription="{}",CreatedAt=DateTime.UtcNow});return Task.CompletedTask;},async s=>{
            await Reject(()=>s.PreviewAsync(f.Admin,Form(f.First,selection with{InternshipEnrollmentId=other})),"mismatched round or program cannot combine");
        });
        await Mutation(app,async db=>{var p=await db.TrainingProgramVersions.SingleAsync(p=>p.ProgramVersionId==preview.Result.Source!.Program.Id);p.Status="Retired";},async s=>Check((await s.StudentAsync(f.First,f.First)).PublishedScore!=null,"retired confirmed program keeps historical credit authority"));
    }
    private static async Task BatchStale(TestApp app,Fixture f,CombinedSelection second,CombinedBatch batch)
    {
        // Temporarily invalidate a synthetic source score and restore it in
        // finally. A failed confirmation must leave no publication log writes.
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<DoAnDbContext>();
        var placement=(await db.InternshipPlacements.FindAsync(second.PlacementId))!;var old=placement.FinalScore;
        placement.FinalScore=null;await db.SaveChangesAsync();
        try{
            await Reject(()=>Act(app,s=>s.PublishBatchAsync(f.Admin,batch.Id)),"changed source invalidates a previously prepared batch");
            Check((await Use(app,s=>s.StudentAsync(f.First,f.First))).PublishedScore==null,"failed batch leaves its earlier valid row unpublished");
        }finally{placement.FinalScore=old;await db.SaveChangesAsync();}
    }
}
