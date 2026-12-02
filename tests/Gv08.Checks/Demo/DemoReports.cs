using System.IO.Compression;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Shared.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Gv08Checks;
internal static partial class AcceptanceDemo
{
    private static IFormFile DemoSource(){
        using var stream=new MemoryStream();
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true))using(var writer=new StreamWriter(zip.CreateEntry("README.txt").Open()))writer.Write("SYNTHETIC DEMO SOURCE. No real student data or credentials.");
        var bytes=stream.ToArray();return new FormFile(new MemoryStream(bytes),0,bytes.Length,"Source","DEMO-source.zip"){Headers=new HeaderDictionary(),ContentType="application/zip"};
    }
    private static async Task Reports(DemoFactory app,State state){
        if(state.Completed.ContainsKey("reports")){Console.WriteLine("Already complete: sample reports and appraisal");return;}
        if(!state.Completed.ContainsKey("matching") || !state.Completed.ContainsKey("internships"))throw new InvalidOperationException("Complete matching and placements first");
        app.Clock.Set("reporting");
        if(state.SampleGroup==0){
            var sample=state.AddedStudents[0];state.SampleGroup=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.ThesisRoundId==state.ThesisRound && m.StudentId==sample && m.MemberStatus=="Active").Select(m=>m.GroupId).SingleAsync());
            state.SampleStudents=await app.Read(db=>db.ThesisGroupMembers.Where(m=>m.GroupId==state.SampleGroup && m.MemberStatus=="Active").OrderBy(m=>m.StudentId).Select(m=>m.StudentId).ToArrayAsync());Save(app,state);
        }
        var group=await app.Read(db=>db.ThesisGroups.Where(g=>g.GroupId==state.SampleGroup).Select(g=>new{Supervisor=g.SupervisorLecturerId!.Value,Leader=g.ThesisGroupMembers.Single(m=>m.MemberStatus=="Active" && m.MemberRole=="Leader").StudentId}).SingleAsync());
        foreach(var (order,name,due) in new[]{(1,"Đề cương",new DateTime(2026,12,8,23,59,0)),(2,"Tiến độ",new DateTime(2026,12,12,23,59,0)),(3,"Báo cáo cuối",new DateTime(2026,12,16,23,59,0))}){
            var page=await app.Use<ThesisMilestoneService,ThesisMilestonePage>(s=>s.ListAsync(state.ThesisRound,new(state.Admin,"Admin")));
            if(!page.Rows.Any(m=>m.Order==order))await app.Use<ThesisMilestoneService,int>(s=>s.SaveAsync(state.ThesisRound,0,new(){Version=page.Version,Name="[DEMO] "+name,Description=Reference,DueDate=due,Order=order},new(state.Admin,"Admin")));
        }
        var milestones=await app.Use<ThesisMilestoneService,ThesisMilestonePage>(s=>s.ListAsync(state.ThesisRound,new(state.Admin,"Admin")));
        foreach(var milestone in milestones.Rows){
            var page=await app.Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(state.SampleGroup,new(group.Leader,"Student")));
            if(!page.Reports.Any(r=>r.MilestoneId==milestone.Id))await app.Use<ThesisReportService,int>(s=>s.SubmitAsync(state.SampleGroup,new(){Version=page.Version,MilestoneId=milestone.Id,WorkCompleted="Nhóm đã phân tích yêu cầu, thiết kế dữ liệu và hoàn thành chức năng minh họa.",Difficulties="Khó khăn minh họa về kiểm soát phiên bản và ràng buộc nghiệp vụ.",NextPlan="Rà soát kiểm thử, hoàn thiện báo cáo và chuẩn bị bảo vệ.",Report=DemoPdf("Thesis group report"),Source=milestone.IsFinal?DemoSource():null,ChangeLogNote=Reference},new(group.Leader,"Student")));
            var review=await app.Use<ThesisReportService,ThesisReportPage>(s=>s.DetailsAsync(state.SampleGroup,new(group.Supervisor,"Lecturer")));
            var report=review.Reports.Single(r=>r.MilestoneId==milestone.Id && r.IsCurrent);
            if(report.Status!="Approved")await app.Use<ThesisReportService,int>(s=>s.FeedbackAsync(state.SampleGroup,report.Id,new(){Version=report.VersionToken,Decision="Approved",Content="GVHD kiểm tra nội dung tổng hợp và duyệt bản hiện hành; ghi nhận nộp muộn trong ví dụ kiểm thử."},new(group.Supervisor,"Lecturer")));
        }
        foreach(var student in state.SampleStudents){
            var placement=await app.Read(db=>db.InternshipPlacements.Where(p=>p.InternshipRoundId==state.InternshipRound && p.StudentId==student).Select(p=>new{p.PlacementId,Supervisor=p.SupervisorLecturerId!.Value,p.InternshipRound.InternshipStart,p.InternshipRound.InternshipEnd}).SingleAsync());
            var weeks=(placement.InternshipEnd.DayNumber-placement.InternshipStart.DayNumber)/7+1;
            for(var week=1;week<=weeks;week++){
                var page=await app.Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(placement.PlacementId,new(student,"Student")));
                if(!page.Diaries.Any(d=>d.Week==week)){
                    var start=placement.InternshipStart.AddDays((week-1)*7);var end=start.AddDays(6)>placement.InternshipEnd?placement.InternshipEnd:start.AddDays(6);
                    await app.Use<InternshipPlacementService,int>(s=>s.AddDiaryAsync(placement.PlacementId,new(){Week=week,Start=start,End=end,Tasks="[DEMO] Phân tích, phát triển và kiểm thử chức năng phần mềm.",Results="Hoàn thành phần việc theo kế hoạch minh họa.",Difficulties="Không sử dụng thông tin thực."},new(student,"Student")));
                }
                page=await app.Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(placement.PlacementId,new(state.Employer,"Employer")));
                var diary=page.Diaries.Single(d=>d.Week==week);
                if(!diary.Confirmed)await app.Use<InternshipPlacementService,int>(s=>s.ReviewDiaryAsync(diary.Id,new(){Version=diary.Version,Note="Doanh nghiệp xác nhận nhật ký minh họa.",Confirm=true},new(state.Employer,"Employer")));
            }
            foreach(var type in new[]{"Outline","Midterm","Final"}){
                var page=await app.Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(placement.PlacementId,new(student,"Student")));
                if(!page.Reports.Any(r=>r.Type==type))await app.Use<InternshipPlacementService,int>(s=>s.SubmitReportAsync(placement.PlacementId,new(){Type=type,File=DemoPdf("Internship "+type),Note=Reference},new(student,"Student")));
                page=await app.Use<InternshipPlacementService,InternshipPlacementDetails>(s=>s.DetailsAsync(placement.PlacementId,new(placement.Supervisor,"Lecturer")));
                var report=page.Reports.Where(r=>r.Type==type).OrderByDescending(r=>r.VersionNumber).First();
                if(report.Status!="Approved")await app.Use<InternshipPlacementService,int>(s=>s.ReviewReportAsync(report.Id,new(){Version=report.Version,Note="GVHD kiểm tra báo cáo tổng hợp và duyệt bản hiện hành."},new(placement.Supervisor,"Lecturer")));
            }
            await Appraise("Internship",placement.PlacementId,placement.Supervisor);
        }
        await Appraise("Thesis",state.SampleGroup,group.Supervisor);
        async Task Appraise(string module,int id,int teacher){
            var row=await app.Use<ExecutionProgressService,ExecutionRow>(s=>s.DetailsAsync(module,id,teacher,"Lecturer"));
            if(!row.Ready)throw new InvalidOperationException("Synthetic progress is incomplete: "+row.Reason);
            if(!row.Appraised)await app.Use<ExecutionProgressService,int>(s=>s.AppraiseAsync(module,id,new(){Version=row.Version,Reason="Thẩm định nội dung tổng hợp qua service; không thay thế phiếu chấm hoặc điểm công bố."},teacher,"Lecturer"));
        }
        state.Completed["reports"]=$"Sample group #{state.SampleGroup}: representative-only 3 milestones and final source ZIP; {state.SampleStudents.Length} independent internships have all weekly diaries and3 reports approved/appraised. Remaining groups intentionally retain missing-progress examples.";Save(app,state);
        Console.WriteLine("PASS DEMO "+state.Completed["reports"]);
    }
}
