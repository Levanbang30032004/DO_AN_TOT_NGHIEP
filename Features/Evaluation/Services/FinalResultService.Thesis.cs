using System.Text.Json;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class FinalResultService
{
    private sealed record ThesisResultSource(FinalResultSlot Slot,IReadOnlyList<ResultComponent> Components,string? Reason,string Version,string? Appraisal);
    private async Task<ThesisResultSource> ThesisSource(FinalResultSlot slot,IReadOnlyList<ResultComponent> evidence,AppliedGradePolicy applied)
    {
        if(defenses==null)return new(slot,[],"Chưa tích hợp GV-07.","",null);
        var s=await defenses.StateAsync(slot.GroupId!.Value);var assignment=s.Enterprises.SingleOrDefault(a=>a.StudentMember.GroupMemberId==slot.Id&&ThesisDefenseService.Assigned(s,a));
        var normalized=slot with{Eligible=s.Eligible,FirstEvaluator=s.Group.SupervisorLecturerId,SecondEvaluator=assignment?.EmployerUserId,SecondEvaluatorName=s.Group.SupervisorLecturer?.LecturerNavigation.FullName,ClassName=s.Group.ThesisGroupMembers.Single(m=>m.GroupMemberId==slot.Id).Student.Class.ClassName,TopicTitle=s.Group.ThesisRegistrations.SingleOrDefault(r=>r.Status=="Approved")?.ThesisTopic.Title,EnterpriseName=assignment?.Company.CompanyName,CouncilName=s.Schedule?.Council.CouncilName};
        string? reason=s.Reason;var components=new List<ResultComponent>();
        if(s.Schedule?.Status!="Published")reason??="Cần lịch bảo vệ đã công bố.";
        if(assignment==null)reason??="Chưa có doanh nghiệp và Employer được xác nhận riêng cho sinh viên đồ án.";
        var all=evidence.Where(c=>c.Target=="ThesisIndividual"&&c.StudentId==slot.StudentId&&c.GroupId==slot.GroupId&&c.PlacementId==null&&c.DefenseScheduleId==s.Schedule?.ScheduleId&&c.DefenseScheduleId!=null).ToArray();
        foreach(var type in new[]{"ThesisSupervisor","ThesisEnterprise"}){
            var cards=all.Where(c=>c.Type==type&&c.EvaluatorId==(type=="ThesisSupervisor"?s.Group.SupervisorLecturerId:assignment?.EmployerUserId)&&c.ThesisEnterpriseAssignmentId==(type=="ThesisEnterprise"?assignment?.AssignmentId:null)&&Valid(c)).ToArray();
            if(cards.Length==1)components.Add(cards[0]);else reason??=cards.Length==0?"Thiếu phiếu cá nhân hợp lệ: "+GradingText.Evaluator(type):"Trùng phiếu thành phần; cần đối chiếu.";
        }
        var council=await defenses.CouncilResultAsync(s,slot.StudentId);
        if(council==null)reason??="Chưa có kết quả hội đồng hiện hành được người có thẩm quyền xác nhận.";
        else{
            var actor=await db.Users.Where(u=>u.UserId==council.Receipt.Confirmer).Select(u=>u.FullName).SingleAsync();
            components.Add(new(0,"DefenseCouncil","ThesisIndividual",council.Receipt.Confirmer,actor,"Kết quả hội đồng theo biên bản xác nhận",council.Receipt.Score,council.Receipt.Reason,council.At,[new(-1,"Điểm hội đồng được xác nhận; không tự tính trung bình thành viên",10,100,1,council.Receipt.Score,council.Receipt.Reference)],null,slot.GroupId,slot.StudentId,1){DefenseScheduleId=s.Schedule!.ScheduleId,CouncilReceiptId=council.LogId,EvidenceFileUrl=council.Receipt.Minutes});
        }
        // No group fallback or reviewer substitution in the new calculation.
        var version=ManagementSupport.Version(new{Version=ThesisDefenseService.StudentVersion(s,slot.StudentId),Policy=applied,Components=components});return new(normalized,components,reason,version,s.Progress?.Version);
    }
    private static Receipt? ParseThesis(AuditLog? log,ThesisResultSource source,AppliedGradePolicy applied)
    {
        if(log?.ActionType!=Published||log.ActorUserId is null or <=0||source.Reason!=null)return null;
        try{
            var r=JsonSerializer.Deserialize<Receipt>(log.DetailDescription??"");var s=source.Slot;
            if(r is not {Format:4}||r.Module!="Thesis"||r.Id!=s.Id||r.StudentId!=s.StudentId||r.RoundId!=s.RoundId||r.GroupId!=s.GroupId||log.EntityId!=Key("Thesis",s.Id)||!Guid.TryParseExact(r.Key,"N",out _)||r.Policy==null||JsonSerializer.Serialize(r.Policy)!=JsonSerializer.Serialize(applied)||r.DefenseVersion!=source.Version||r.AppraisalVersion!=source.Appraisal||r.Components.Count!=3||r.Components.Select(c=>c.Type).Distinct().Count()!=3||r.SourceVersion!=SourceVersion(s,source.Components)||r.SourceVersion!=SourceVersion(s,r.Components)||r.Final!=s.StoredScore)return null;
            var values=r.Components.ToDictionary(c=>c.Type,c=>c.Total);return applied.Definition.Total(values)==r.Final?r:null;
        }catch(Exception ex)when(ex is JsonException or ArgumentException or NullReferenceException or GradingRuleException){return null;}
    }
    private async Task<FinalResultCalculation> BuildThesis(FinalResultSlot slot,AuditLog? log,IReadOnlyList<ResultComponent> evidence,AppliedGradePolicy applied)
    {
        var source=await ThesisSource(slot,evidence,applied);var published=ParseThesis(log,source,applied);decimal? final=source.Reason==null?applied.Definition.Total(source.Components.ToDictionary(c=>c.Type,c=>c.Total)):null;
        var weights=new ResultWeights(applied.Definition.Parts.Single(p=>p.Type=="ThesisSupervisor").Weight,applied.Definition.Parts.Single(p=>p.Type=="ThesisEnterprise").Weight);
        return new(source.Slot,weights,source.Components,final,source.Reason,ManagementSupport.Version(new{source.Version,Revision=log?.LogId}),log?.LogId??0,published!=null,log!=null&&log.ActionType!=Withdrawn){Policy=applied,AppraisalVersion=source.Appraisal,DefenseVersion=source.Version,EligibleForGrading=source.Slot.Eligible};
    }
}
