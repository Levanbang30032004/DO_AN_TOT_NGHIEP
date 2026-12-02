using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private sealed record RevalidationCheckpoint(int Student,CombinedSelection Selection,decimal Score,long CombinedReceipt,long InternshipReceipt);
    private static async Task SourceRevalidation(DemoFactory app,State state){
        if(state.Completed.ContainsKey("source-revalidation")){Console.WriteLine("Already complete: source withdrawal/revalidation guard");return;}
        var student=state.AddedStudents[0];var file=Path.Combine(app.Folder,"source-revalidation.json");
        var detail=await app.Use<CombinedResultService,CombinedDetails>(s=>s.DetailsAsync(state.Admin,student));
        RevalidationCheckpoint checkpoint;
        if(File.Exists(file))checkpoint=JsonSerializer.Deserialize<RevalidationCheckpoint>(File.ReadAllText(file))!;
        else{
            var source=detail.Result.Source??throw new InvalidOperationException("Published sample required");
            checkpoint=new(student,source.Selection,source.Final,detail.History.First(h=>h.Action=="Công bố").Id,source.Internship.ReceiptId);
            File.WriteAllText(file,JsonSerializer.Serialize(checkpoint));
        }
        var selected=checkpoint.Selection;
        var course=await app.Use<FinalResultService,VerifiedCoursePublication?>(s=>s.PublishedForCombinationAsync(state.Admin,"Admin",student,"Internship",selected.PlacementId));
        if(course?.ReceiptId==checkpoint.InternshipReceipt){
            var current=await app.Use<FinalResultService,FinalResultCalculation>(s=>s.CalculateAsync(state.Admin,"Internship",selected.PlacementId));
            await app.Use<FinalResultService,int>(async s=>{await s.WithdrawAsync(state.Admin,"Internship",selected.PlacementId,new(){Version=current.Version,Reason="KIỂM THỬ: thu hồi điểm nguồn để kiểm biên nhận tổng hợp hết hiệu lực, giữ nguyên mọi phiếu."});return 0;});
            var hidden=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
            if(hidden.PublishedScore.HasValue || hidden.Source is not null)throw new InvalidOperationException("Withdrawn source must hide combined score and source snapshot");
            Console.WriteLine("PASS DEMO source withdrawal hides the combined result");course=null;
        }
        if(course is null){
            var preview=await app.Use<FinalResultService,ResultPreview>(s=>s.PreviewAsync(state.Admin,"Internship",selected.PlacementId));
            if(!preview.Result.Ready)throw new InvalidOperationException(preview.Result.Reason);
            await app.Use<FinalResultService,bool>(s=>s.PublishAsync(state.Admin,"Internship",selected.PlacementId,preview.Token));
        }
        detail=await app.Use<CombinedResultService,CombinedDetails>(s=>s.DetailsAsync(state.Admin,student));
        if(!detail.Result.PublishedScore.HasValue){
            var hidden=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
            var withdrawn=detail.History.Any(h=>h.Id>checkpoint.CombinedReceipt && h.Action=="Thu hồi");
            if(hidden.PublishedScore.HasValue || !withdrawn && !detail.Result.RequiresWithdrawal)throw new InvalidOperationException("New course receipt must require combined withdrawal and explicit revalidation");
            Console.WriteLine("PASS DEMO replacing a source receipt cannot silently revalidate the old aggregate");
            if(!withdrawn)await app.Use<CombinedResultService,int>(async s=>{await s.WithdrawAsync(state.Admin,student,new(){Version=detail.Result.Version,Reason="KIỂM THỬ: thu hồi tổng hợp sau thay biên nhận nguồn; đối chiếu lại đúng hai lần học.",Confirm=true});return 0;});
            var preview=await app.Use<CombinedResultService,CombinedPreview>(s=>s.PreviewAsync(state.Admin,new(){StudentId=student,InternshipEnrollmentId=selected.InternshipEnrollmentId,PlacementId=selected.PlacementId,ThesisEnrollmentId=selected.ThesisEnrollmentId,GroupMemberId=selected.GroupMemberId,Reference="KIỂM THỬ: xác nhận lại rõ hai đăng ký và hai kết quả sau khi điểm nguồn được công bố lại."}));
            await app.Use<CombinedResultService,int>(async s=>{await s.PublishAsync(state.Admin,student,preview.Token);return 0;});
        }
        var own=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
        var archived=await app.Use<CombinedResultService,CombinedArchive>(s=>s.ArchiveAsync(state.Admin,checkpoint.CombinedReceipt));
        if(own.PublishedScore!=checkpoint.Score || own.Source?.Internship.ReceiptId==checkpoint.InternshipReceipt || archived.Source.Internship.ReceiptId!=checkpoint.InternshipReceipt)throw new InvalidOperationException("Source revalidation must preserve history and bind the new receipt");
        File.WriteAllBytes(Path.Combine(app.Folder,$"DEMO_KET_QUA_{student}.xlsx"),await app.Use<CombinedResultService,byte[]>(s=>s.StudentExportAsync(student,student)));
        state.Completed["source-revalidation"]="Source withdrawal and replacement hide aggregate; explicit withdrawal/preview/reconfirmation binds new receipt; archived original preserved";Save(app,state);
        Console.WriteLine("PASS DEMO "+state.Completed["source-revalidation"]);
    }
}
