using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private sealed record HistoryCheckpoint(int Student,CombinedSelection Selection,decimal Score,long OriginalReceipt);
    private static async Task CombinedHistoryDemo(DemoFactory app,State state){
        if(state.Completed.ContainsKey("combined-history")){Console.WriteLine("Already complete: combined withdrawal/history");return;}
        var student=state.AddedStudents[0];var file=Path.Combine(app.Folder,"combined-history.json");
        var detail=await app.Use<CombinedResultService,CombinedDetails>(s=>s.DetailsAsync(state.Admin,student));
        HistoryCheckpoint checkpoint;
        if(File.Exists(file))checkpoint=JsonSerializer.Deserialize<HistoryCheckpoint>(File.ReadAllText(file))!;
        else{
            if(detail.Result.Source is null || !detail.Result.PublishedScore.HasValue)throw new InvalidOperationException("Published sample required for withdrawal demonstration");
            checkpoint=new(student,detail.Result.Source.Selection,detail.Result.PublishedScore.Value,detail.History.First(h=>h.Action=="Công bố").Id);
            File.WriteAllText(file,JsonSerializer.Serialize(checkpoint));
        }
        if(!detail.History.Any(h=>h.Id>checkpoint.OriginalReceipt && h.Action=="Thu hồi")){
            await app.Use<CombinedResultService,int>(async s=>{await s.WithdrawAsync(state.Admin,student,new(){Version=detail.Result.Version,Reason="KIỂM THỬ: minh họa thu hồi có lý do, giữ nguồn và biên nhận lịch sử trước khi xác nhận lại.",Confirm=true});return 0;});
            var hidden=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
            if(hidden.PublishedScore.HasValue)throw new InvalidOperationException("Withdrawn combined score must be hidden from Student");
        }
        detail=await app.Use<CombinedResultService,CombinedDetails>(s=>s.DetailsAsync(state.Admin,student));
        if(!detail.Result.PublishedScore.HasValue){
            if(detail.Result.Selection!=checkpoint.Selection)throw new InvalidOperationException("Withdrawal must retain the explicitly selected historical attempts");
            var selected=checkpoint.Selection;
            var preview=await app.Use<CombinedResultService,CombinedPreview>(s=>s.PreviewAsync(state.Admin,new(){StudentId=student,InternshipEnrollmentId=selected.InternshipEnrollmentId,PlacementId=selected.PlacementId,ThesisEnrollmentId=selected.ThesisEnrollmentId,GroupMemberId=selected.GroupMemberId,Reference="KIỂM THỬ: đối chiếu lại đúng hai đăng ký và hai biên nhận sau thu hồi; không chọn lần học tự động."}));
            await app.Use<CombinedResultService,int>(async s=>{await s.PublishAsync(state.Admin,student,preview.Token);return 0;});
        }
        var archived=await app.Use<CombinedResultService,CombinedArchive>(s=>s.ArchiveAsync(state.Admin,checkpoint.OriginalReceipt));
        var current=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
        if(current.PublishedScore!=checkpoint.Score || archived.Source.Final!=checkpoint.Score)throw new InvalidOperationException("Current and archived result must preserve the original course scores");
        state.Completed["combined-history"]="One synthetic combined result withdrawn with reason, hidden from Student, historical attempts retained, explicitly previewed/reconfirmed; original archive retained";Save(app,state);
        Console.WriteLine("PASS DEMO "+state.Completed["combined-history"]);
    }
    private static async Task VerifyDemo(DemoFactory app,State state){
        await Preserve(app,true);await DoAnTotNghiep.Data.Stage3SchemaVerifier.VerifyAsync(app.Connection);
        var checks=new List<string>();
        void Check(bool condition,string label){if(!condition)throw new InvalidOperationException(label);checks.Add(label);Console.WriteLine("PASS DEMO VERIFY "+label);}
        var roster=await app.Read(db=>db.Students.Where(s=>state.Students.Contains(s.StudentId)).Select(s=>new{s.StudentId,s.Gpa,s.TrainingProgramVersionId,Department=s.Class.Major.DepartmentId}).ToArrayAsync());
        Check(roster.Length==321 && roster.Count(s=>s.Gpa>=2 && s.Gpa<=4)==318 && roster.Count(s=>s.Gpa==null)==3,"321 profiles /318 eligible /3 missing GPA retained");
        Check(roster.All(s=>s.TrainingProgramVersionId==state.Program && s.Department==state.Department),"All scenario students share the exact program and faculty");
        Check(await app.Read(db=>db.Lecturers.CountAsync(l=>state.Lecturers.Contains(l.LecturerId) && l.DepartmentId==state.Department && l.LecturerNavigation.IsActive))==22,"22 active lecturers in the scenario faculty");
        foreach(var module in new[]{"Internship","Thesis"}){
            var enrollments=await app.Read(db=>db.CourseEnrollments.Where(e=>module=="Internship"?e.InternshipRoundId==state.InternshipRound:e.ThesisRoundId==state.ThesisRound).Select(e=>new{e.StudentId,e.SupervisorLecturerId}).ToArrayAsync());
            Check(enrollments.Length==321 && enrollments.Count(e=>e.SupervisorLecturerId!=null)==318 && enrollments.Where(e=>e.SupervisorLecturerId!=null).GroupBy(e=>e.SupervisorLecturerId).All(g=>g.Count()<=20),module+" enrollment /official assignment /student-cap invariants");
        }
        Check(await app.Read(db=>db.ThesisTopics.CountAsync(t=>t.ThesisRoundId==state.ThesisRound && t.ApprovalStatus=="Approved" && t.MaxGroupCount==5 && t.MaxStudentsPerGroup==4))==22,"22 approved topics with separate group and member limits");
        var groups=await app.Read(db=>db.ThesisGroups.Where(g=>g.ThesisRoundId==state.ThesisRound).Select(g=>new{Members=g.ThesisGroupMembers.Count(m=>m.MemberStatus=="Active"),Approved=g.ThesisRegistrations.Count(r=>r.Status=="Approved"),g.SupervisorLecturerId,Quota=g.SupervisorLecturer!.MaxThesisQuota}).ToArrayAsync());
        Check(groups.Length==84 && groups.Sum(g=>g.Members)==318 && groups.All(g=>g.Members is >0 and <=4 && g.Approved==1) && groups.GroupBy(g=>g.SupervisorLecturerId).All(g=>g.Count()<=Math.Min(5,g.First().Quota)),"84 matched groups /318 members /existing group quotas preserved");
        Check(await app.Read(db=>db.InternshipPlacements.CountAsync(p=>p.InternshipRoundId==state.InternshipRound && p.Status=="Active" && p.SupervisorLecturerId!=null))==318,"318 active internship placements");
        foreach(var student in state.SampleStudents){
            var own=await app.Use<CombinedResultService,CombinedCalculation>(s=>s.StudentAsync(student,student));
            Check(own.PublishedScore.HasValue && own.Source is not null && own.Source.Program.Id==state.Program && own.Source.Internship.ReceiptId>0 && own.Source.Thesis.ReceiptId>0,"Published sample has two independent course receipts and exact historical program");
        }
        var report=new{Database=DemoFactory.Database,Students=roster.Length,Eligible=318,MissingGpa=3,Lecturers=22,Topics=22,Groups=groups.Length,Placements=318,PublishedSamples=state.SampleStudents.Length,Checks=checks,Original40TableHashesPreserved=true,SchemaVerified=true,MainWrites=0};
        File.WriteAllText(Path.Combine(app.Folder,"verification.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        state.Completed["verification"]=$"{checks.Count} scenario invariants, original40-table hashes and full schema verified";Save(app,state);
        Console.WriteLine($"Passed: {checks.Count}, Failed: 0, Skipped: 0; synthetic SQL scenario invariants");
    }
}
