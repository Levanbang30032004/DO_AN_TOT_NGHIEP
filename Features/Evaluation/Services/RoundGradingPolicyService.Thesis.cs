using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class RoundGradingPolicyService
{
    public async Task<AppliedGradePolicy?> ReadAsync(string module,int round)
    {
        if(module=="Internship")return await ReadAsync(round);
        GradingRules.Require(module=="Thesis","Học phần không hợp lệ.");if(!db.Stage3Enabled)return null;
        var key="Thesis:"+round;var row=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==Entity&&l.EntityId==key).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();if(row==null)return null;
        AppliedGradePolicy? policy=null;try{policy=JsonSerializer.Deserialize<AppliedGradePolicy>(row.DetailDescription??"");}catch(JsonException){}
        GradingRules.Require(row.ActorUserId is >0&&row.ActionType=="GV07.PolicyApplied"&&policy is {LogId:0}&&policy.RoundId==round&&policy.Definition is {Module:"Thesis",Valid:true},"Biên nhận chính sách đồ án không hợp lệ; cần đối chiếu.",409);return policy! with{LogId=row.LogId};
    }
    public async Task<bool> HasThesisHistoryAsync(int round)
    {
        if(await db.Evaluations.AnyAsync(e=>e.ThesisGroup!=null&&e.ThesisGroup.ThesisRoundId==round)||await db.ThesisGroupMembers.AnyAsync(m=>m.ThesisRoundId==round&&m.FinalIndividualScore!=null))return true;
        var keys=await db.ThesisGroupMembers.Where(m=>m.ThesisRoundId==round).Select(m=>"Thesis:"+m.GroupMemberId).ToArrayAsync();
        return await db.AuditLogs.AnyAsync(l=>l.EntityName=="FinalResultPublication"&&keys.Contains(l.EntityId!));
    }
    public Task<bool> HasLegacyThesisHistoryAsync(int round)=>db.Evaluations.AnyAsync(e=>e.ThesisGroup!=null&&e.ThesisGroup.ThesisRoundId==round&&e.DefenseScheduleId==null);
    public async Task<RoundPolicyPage> ThesisPageAsync(int round,int admin)
    {
        await GradingRules.AuthorizeAsync(db,new(admin,"Admin"),"Admin");GradingRules.Require(db.Stage3Enabled,"Cần schema GV-07.",409);
        var r=await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.ThesisRoundId==round);GradingRules.Require(r!=null,"Không tìm thấy đợt đồ án.",404);
        var policy=await ReadAsync("Thesis",round);var frozen=await HasThesisHistoryAsync(round);
        return new(round,r!.RoundName,r.Status,ManagementSupport.Version(new{Round=round,r.Status,Policy=policy?.LogId,Frozen=frozen}),policy,frozen);
    }
    public async Task ApplyThesisAsync(ThesisPolicyForm form,int admin)
    {
        GradingRules.Validate(form);GradingRules.Require(form.Confirm&&form.SupervisorWeight.HasValue&&form.EnterpriseWeight.HasValue&&form.CouncilWeight.HasValue,"Nhập đủ ba trọng số và xác nhận; không tự áp dụng mặc định.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);
        var page=await ThesisPageAsync(form.RoundId,admin);GradingRules.Current(form.Version,page.Version);GradingRules.Require(!page.Frozen,"Đợt đã có phiếu/điểm hoặc lịch sử công bố; giữ nguyên chính sách lịch sử.",409);
        GradingRules.Require(page.Status is "Draft" or "Open" or "InProgress" or "Defense","Đợt đã đóng.",409);
        var policy=new GradePolicy("Thesis",(page.Policy?.Definition.Version??0)+1,form.Reference.Trim(),false,[new("ThesisSupervisor",form.SupervisorWeight!.Value),new("ThesisEnterprise",form.EnterpriseWeight!.Value),new("DefenseCouncil",form.CouncilWeight!.Value)]);
        GradingRules.Require(policy.Valid,"Ba trọng số phải dương, tối đa hai chữ số thập phân, tổng đúng 100%.");
        db.AuditLogs.Add(new(){ActorUserId=admin,EntityName=Entity,EntityId="Thesis:"+form.RoundId,ActionType="GV07.PolicyApplied",CreatedAt=clock.GetUtcNow().UtcDateTime,DetailDescription=JsonSerializer.Serialize(new AppliedGradePolicy(0,form.RoundId,policy))});await db.SaveChangesAsync();await tx.CommitAsync();
    }
}
