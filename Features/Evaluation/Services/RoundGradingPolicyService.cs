using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed record GradePart(string Type,decimal Weight);
public sealed record GradePolicy(string Module,int Version,string Reference,bool Official,IReadOnlyList<GradePart> Parts)
{
    public bool Valid=>Version>0&&!string.IsNullOrWhiteSpace(Reference)&&Parts.Count is 2 or 3&&
        Parts.Select(p=>p.Type).Distinct().Count()==Parts.Count&&Parts.All(p=>p.Weight>0&&p.Weight<100&&decimal.Round(p.Weight,2)==p.Weight)&&Parts.Sum(p=>p.Weight)==100&&
        (Module=="Internship"?Parts.Count==2&&Parts.Any(p=>p.Type=="Enterprise")&&Parts.Any(p=>p.Type=="InternshipLecturer"):
         Module=="Thesis"&&Parts.Count==3&&Parts.Any(p=>p.Type=="ThesisSupervisor")&&Parts.Any(p=>p.Type=="ThesisEnterprise")&&Parts.Any(p=>p.Type=="DefenseCouncil"));
    public decimal Total(IReadOnlyDictionary<string,decimal> values)
    {
        if(!Valid||values.Count!=Parts.Count||Parts.Any(p=>!values.TryGetValue(p.Type,out var value)||value<0||value>10))throw new GradingRuleException("Thiếu thành phần hoặc chính sách/điểm chưa hợp lệ.");
        return decimal.Round(Parts.Sum(p=>values[p.Type]*p.Weight)/100m,2,MidpointRounding.AwayFromZero);
    }
}
public sealed record AppliedGradePolicy(long LogId,int RoundId,GradePolicy Definition);
public sealed record RoundPolicyPage(int RoundId,string Round,string Status,string Version,AppliedGradePolicy? Policy,bool Frozen);
public sealed class RoundPolicyForm
{
    public int RoundId{get;set;}
    public string Version{get;set;}="";
    public string Reference{get;set;}="";
    public bool Confirm{get;set;}
}
// AuditLogs already provides append-only version history. No new policy table,
// automatic rollout, or changes to historical configuration/receipts.
public sealed partial class RoundGradingPolicyService(DoAnDbContext db,TimeProvider clock)
{
    public const string Entity="RoundGradingPolicy";
    private static string Key(int round)=>"Internship:"+round;
    public async Task<AppliedGradePolicy?> ReadAsync(int round)
    {
        if(!db.Stage3Enabled)return null;
        var key=Key(round);var row=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==Entity&&l.EntityId==key).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
        if(row==null)return null;
        AppliedGradePolicy? policy=null;
        try{policy=JsonSerializer.Deserialize<AppliedGradePolicy>(row.DetailDescription??"");}catch(JsonException){}
        GradingRules.Require(row.ActionType=="GV06.PolicyApplied"&&policy!=null&&policy.RoundId==round&&policy.LogId==0&&policy.Definition.Module=="Internship"&&policy.Definition.Valid,
            "Lịch sử chính sách không hợp lệ; cần đối chiếu, không tự dùng mặc định.",409);
        return policy! with{LogId=row.LogId};
    }
    public async Task<RoundPolicyPage> PageAsync(int round,int admin)
    {
        await GradingRules.AuthorizeAsync(db,new(admin,"Admin"),"Admin");
        GradingRules.Require(db.Stage3Enabled,"Chính sách theo đợt cần schema Stage3.",409);
        var r=await db.InternshipRounds.AsNoTracking().SingleOrDefaultAsync(r=>r.InternshipRoundId==round);
        GradingRules.Require(r!=null,"Không tìm thấy đợt thực tập.",404);var policy=await ReadAsync(round);
        var frozen=await HasHistoryAsync(round);
        return new(round,r!.RoundName,r.Status,ManagementSupport.Version(new{Round=round,r.Status,Policy=policy?.LogId,Frozen=frozen}),policy,frozen);
    }
    public async Task<bool> HasHistoryAsync(int round)
    {
        if(await db.Evaluations.AnyAsync(e=>e.InternshipPlacement!=null&&e.InternshipPlacement.InternshipRoundId==round)||await db.InternshipPlacements.AnyAsync(p=>p.InternshipRoundId==round&&p.FinalScore!=null))return true;
        var keys=await db.InternshipPlacements.Where(p=>p.InternshipRoundId==round).Select(p=>"Internship:"+p.PlacementId).ToArrayAsync();
        return await db.AuditLogs.AnyAsync(l=>l.EntityName=="FinalResultPublication"&&keys.Contains(l.EntityId!));
    }
    public async Task RequireForGradingAsync(int round)
    {
        GradingRules.Require(await ReadAsync(round)!=null||await HasHistoryAsync(round),"Admin cần xác nhận chính sách 50/50 cho đợt mới trước khi chấm điểm.",409);
    }
    public async Task ApplyAsync(RoundPolicyForm form,int admin)
    {
        var reference=form.Reference?.Trim();
        GradingRules.Require(form.Confirm&&reference?.Length is >0 and <=300,"Cần nguồn và xác nhận áp dụng 50/50 cho đúng đợt.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db);var page=await PageAsync(form.RoundId,admin);
        GradingRules.Current(form.Version,page.Version);GradingRules.Require(!page.Frozen,"Đợt đã có phiếu/điểm/lịch sử công bố; giữ nguyên chính sách lịch sử.",409);
        GradingRules.Require(page.Status is "Draft" or "Open" or "InProgress","Đợt đã đóng hoặc không cho đổi chính sách.",409);
        var definition=new GradePolicy("Internship",(page.Policy?.Definition.Version??0)+1,reference!,false,[new("Enterprise",50),new("InternshipLecturer",50)]);
        db.AuditLogs.Add(new(){ActorUserId=admin,EntityName=Entity,EntityId=Key(form.RoundId),ActionType="GV06.PolicyApplied",CreatedAt=clock.GetUtcNow().UtcDateTime,
            DetailDescription=JsonSerializer.Serialize(new AppliedGradePolicy(0,form.RoundId,definition))});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
}
