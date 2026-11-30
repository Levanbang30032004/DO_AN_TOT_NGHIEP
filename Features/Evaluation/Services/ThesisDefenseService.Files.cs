using DoAnTotNghiep.Features.Thesis.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class ThesisDefenseService
{
    public async Task<string> ArchivedMinutesAsync(long logId,GradingActor actor,FinalResultService results)
    {
        await Authorize(actor,AppRoles.All);var log=await db.AuditLogs.AsNoTracking().SingleOrDefaultAsync(l=>l.LogId==logId&&l.EntityName==CouncilEntity&&l.ActionType=="GV07.CouncilConfirmed");GradingRules.Require(log!=null,"Không tìm thấy biên nhận.",404);CouncilResultReceipt? receipt=null;try{receipt=JsonSerializer.Deserialize<CouncilResultReceipt>(log!.DetailDescription??"");}catch(JsonException){}GradingRules.Require(receipt!=null&&receipt.Confirmer==log!.ActorUserId,"Biên nhận không hợp lệ.",409);
        var group=await db.ThesisDefenseSchedules.Where(s=>s.ScheduleId==receipt!.ScheduleId).Select(s=>s.GroupId).SingleAsync();var state=await ScopedAsync(group,actor);
        if(actor.Role==AppRoles.Admin||actor.Role==AppRoles.Lecturer&&state.Schedule?.Council.Members.Any(m=>m.IsActive&&m.CanConfirm&&m.LecturerId==actor.UserId)==true)return receipt!.Minutes;
        var current=await CouncilResultAsync(state,receipt!.StudentId);GradingRules.Require(current?.LogId==logId,"Biên bản lịch sử chưa được phép công khai trong phạm vi này.",404);return await MinutesAsync(group,receipt.StudentId,actor,results);
    }
    public async Task<(FileStream Stream,string ContentType,string Name)> DownloadReportAsync(int id,bool source,GradingActor actor,PrivateThesisFiles reports)
    {
        await Authorize(actor,AppRoles.All);var r=await db.ThesisSubmissions.AsNoTracking().SingleOrDefaultAsync(r=>r.SubmissionId==id);GradingRules.Require(r!=null,"Không tìm thấy báo cáo.",404);await ScopedAsync(r!.GroupId,actor);
        GradingRules.Require(r.Status=="Approved"&&!await db.ThesisSubmissions.AnyAsync(n=>n.GroupId==r.GroupId&&n.MilestoneId==r.MilestoneId&&n.VersionNumber>r.VersionNumber),"Chỉ dùng bản báo cáo hiện hành đã duyệt trong phạm vi bảo vệ.",404);
        GradingRules.Require(!source||r.SourceCodeUrl==r.ReportFileUrl.Replace("report.pdf","source.zip",StringComparison.Ordinal),"Chưa có mã nguồn được phép truy cập.",404);
        var content=await reports.ReadContentAsync(r.ReportFileUrl,r.GroupId,r.MilestoneId,r.VersionNumber,r.SubmittedByStudentId);GradingRules.Require(content!=null,"Không tìm thấy nội dung minh chứng hợp lệ.",404);var stream=await reports.OpenAsync(r.ReportFileUrl,source,content!);GradingRules.Require(stream!=null,"Không tìm thấy tệp.",404);return(stream!,source?"application/zip":"application/pdf",source?"ma-nguon-do-an.zip":"bao-cao-do-an.pdf");
    }
    public async Task<string> MinutesAsync(int group,int student,GradingActor actor,FinalResultService results)
    {
        var s=await ScopedAsync(group,actor);var r=await CouncilResultAsync(s,student);GradingRules.Require(r!=null,"Không tìm thấy biên nhận hội đồng hiện hành.",404);
        if(actor.Role==AppRoles.Student){GradingRules.Require(actor.UserId==student,"Không tìm thấy biên bản trong phạm vi.",404);var m=s.Group.ThesisGroupMembers.SingleOrDefault(m=>m.StudentId==student&&m.MemberStatus=="Active");var published=m==null?null:await results.StudentAsync(student,"Thesis",m.GroupMemberId);GradingRules.Require(published?.Components.Any(c=>c.CouncilReceiptId==r!.LogId)==true,"Biên bản chưa được phép công khai.",404);}
        if(actor.Role==AppRoles.Employer)GradingRules.Require(s.Enterprises.Any(a=>a.StudentMember.StudentId==student&&a.EmployerUserId==actor.UserId&&Assigned(s,a)),"Biên bản ngoài phân công doanh nghiệp.",404);
        return r!.Receipt.Minutes;
    }
    public async Task<bool> CanReadCouncilCardAsync(int id,GradingActor actor)
    {
        if(actor.Role!=AppRoles.Lecturer)return false;await Authorize(actor,AppRoles.Lecturer);var e=await db.Evaluations.AsNoTracking().Where(e=>e.EvaluationId==id&&e.DefenseScheduleId!=null&&e.Template.EvaluatorType=="DefenseCouncil").Select(e=>new{e.ThesisGroupId,e.StudentId}).SingleOrDefaultAsync();if(e==null)return false;
        var s=await ScopedAsync(e.ThesisGroupId!.Value,actor);return MemberOf(s,e.StudentId!.Value)&&s.Schedule?.Council.Members.Any(m=>m.IsActive&&m.CanConfirm&&m.LecturerId==actor.UserId)==true;
    }
}
