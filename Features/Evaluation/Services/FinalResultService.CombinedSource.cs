using System.Text.Json;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed record VerifiedCoursePublication(string Module,int Id,int StudentId,int RoundId,long ReceiptId,DateTime PublishedAt,decimal Score,string Policy,string Version);
public sealed partial class FinalResultService
{
    // A combined result consumes the confirmed publication, not a fresh GPA or
    // readiness decision. No writes, regrading, or change to legacy receipts.
    public async Task<VerifiedCoursePublication?> PublishedForCombinationAsync(int actor,string role,int student,string module,int id)
    {
        await GradingRules.AuthorizeAsync(db,new(actor,role),AppRoles.Admin,AppRoles.Student);
        GradingRules.Require(role!=AppRoles.Student||actor==student,"Không tìm thấy kết quả trong phạm vi.",404);Module(module);
        try { return await PublishedForCombinationCore(student,module,id); }
        catch(Exception e)when(e is JsonException or NullReferenceException or ArgumentException or InvalidOperationException or OverflowException or GradingRuleException){return null;}
    }
    private async Task<VerifiedCoursePublication?> PublishedForCombinationCore(int student,string module,int id)
    {
        var slot=await Slots(module).SingleOrDefaultAsync(s=>s.Id==id&&s.StudentId==student);if(slot==null)return null;
        var log=await Last(module,id);if(log?.ActionType!=Published||log.ActorUserId is null or <=0)return null;
        Receipt? r;try{r=JsonSerializer.Deserialize<Receipt>(log.DetailDescription??"");}catch(JsonException){return null;}
        if(r==null||r.Module!=module||r.Id!=id||r.StudentId!=student||r.RoundId!=slot.RoundId||r.GroupId!=slot.GroupId||r.Final!=slot.StoredScore||r.Final<0||r.Final>10||!Guid.TryParseExact(r.Key,"N",out _))return null;
        var evidence=await LoadEvidence([slot]);
        if(r.Format is 2 or 3){
            if(Parse(log,slot,evidence)==null)return null;
            if(r.Format==3){if(module!="Internship"||roundPolicies==null||r.Policy==null||JsonSerializer.Serialize(await roundPolicies.ReadAsync(slot.RoundId))!=JsonSerializer.Serialize(r.Policy)||!r.Policy.Definition.Valid||r.Policy.Definition.Total(r.Components.ToDictionary(c=>c.Type,c=>c.Total))!=r.Final)return null;}
        }else if(r.Format==4&&module=="Thesis"){
            if(roundPolicies==null||r.Policy==null||!r.Policy.Definition.Valid||JsonSerializer.Serialize(await roundPolicies.ReadAsync("Thesis",slot.RoundId))!=JsonSerializer.Serialize(r.Policy)||r.Components.Count!=3||r.Components.Select(c=>c.Type).Distinct().Count()!=3)return null;
            var assignment=await db.ThesisEnterpriseAssignments.AsNoTracking().Where(a=>a.GroupMemberId==id&&a.Status=="Active"&&a.Company.EmployerUserId==a.EmployerUserId&&a.Company.VerificationStatus=="Approved"&&a.Employer.IsActive).SingleOrDefaultAsync();if(assignment==null)return null;
            slot=slot with{FirstEvaluator=slot.FirstEvaluator,SecondEvaluator=assignment.EmployerUserId,Eligible=true};
            var selected=new List<ResultComponent>();
            foreach(var type in new[]{"ThesisSupervisor","ThesisEnterprise"}){
                var card=evidence.Where(c=>c.Type==type&&c.Target=="ThesisIndividual"&&c.StudentId==student&&c.GroupId==slot.GroupId&&c.DefenseScheduleId!=null&&c.EvaluatorId==(type=="ThesisSupervisor"?slot.FirstEvaluator:assignment.EmployerUserId)&&c.ThesisEnterpriseAssignmentId==(type=="ThesisEnterprise"?assignment.AssignmentId:null)&&Valid(c)).ToArray();if(card.Length!=1)return null;selected.Add(card[0]);
            }
            var council=r.Components.SingleOrDefault(c=>c.Type=="DefenseCouncil");if(council?.CouncilReceiptId==null||council.DefenseScheduleId==null||council.StudentId!=student||council.GroupId!=slot.GroupId)return null;
            if(selected.Any(c=>c.DefenseScheduleId!=council.DefenseScheduleId))return null;
            var councilKey=council.DefenseScheduleId+":"+student;
            var last=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==ThesisDefenseService.CouncilEntity&&l.EntityId==councilKey).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
            if(last?.LogId!=council.CouncilReceiptId||last.ActionType!="GV07.CouncilConfirmed")return null;
            CouncilResultReceipt? cr;try{cr=JsonSerializer.Deserialize<CouncilResultReceipt>(last.DetailDescription??"");}catch(JsonException){return null;}
            if(cr==null||cr.StudentId!=student||cr.ScheduleId!=council.DefenseScheduleId||cr.Score!=council.Total||cr.Minutes!=council.EvidenceFileUrl||cr.Confirmer!=last.ActorUserId||cr.Confirmer!=council.EvaluatorId||cr.Reason!=council.Comment)return null;
            var schedule=await db.ThesisDefenseSchedules.AsNoTracking().Include(s=>s.Council).ThenInclude(c=>c.Members).SingleOrDefaultAsync(s=>s.ScheduleId==cr.ScheduleId&&s.GroupId==slot.GroupId&&s.ThesisRoundId==slot.RoundId&&s.Status=="Published");
            if(schedule?.Council.Status!="Active"||!schedule.Council.Members.Any(m=>m.IsActive&&m.CanConfirm&&m.LecturerId==cr.Confirmer))return null;
            var cards=evidence.Where(c=>c.Type=="DefenseCouncil"&&c.DefenseScheduleId==cr.ScheduleId&&c.Target=="ThesisIndividual"&&c.StudentId==student&&c.GroupId==slot.GroupId&&Valid(c)).OrderBy(c=>c.EvaluationId).ToArray();
            if(!cr.Cards.SequenceEqual(cards.Select(c=>c.EvaluationId))||!schedule.Council.Members.Any(m=>m.IsActive&&m.RequiredToScore)||schedule.Council.Members.Where(m=>m.IsActive&&m.RequiredToScore).Any(m=>cards.Count(c=>c.EvaluatorId==m.LecturerId)!=1))return null;
            selected.Add(council);
            if(r.SourceVersion!=SourceVersion(slot,selected)||r.SourceVersion!=SourceVersion(slot,r.Components)||r.Policy.Definition.Total(r.Components.ToDictionary(c=>c.Type,c=>c.Total))!=r.Final)return null;
            if(defenses==null||r.AppraisalVersion==null||r.DefenseVersion!=await defenses.PublicationVersionAsync(slot.GroupId!.Value,student,r.AppraisalVersion,r.Policy,selected))return null;
        }else return null;
        // Bind the historical appraisal receipt/revocation. Rechecking the GPA
        // today would incorrectly revoke a previously confirmed course result.
        if(r.Format is 3 or 4){
            var entity=module=="Internship"?"GV05.InternshipProgress":"GV05.ThesisProgress";var key=(module=="Internship"?id:slot.GroupId!.Value).ToString();
            var appraisal=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==entity&&l.EntityId==key&&(l.ActionType=="GV05.Appraised"||l.ActionType=="GV05.AppraisalRevoked")).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
            if(appraisal?.ActionType!="GV05.Appraised")return null;
            try{using var d=JsonDocument.Parse(appraisal.DetailDescription??"");var fingerprint=d.RootElement.GetProperty("Fingerprint").GetString();if(r.AppraisalVersion!=ManagementSupport.Version(new{fingerprint,Receipt=(long?)appraisal.LogId}))return null;}catch(Exception e)when(e is JsonException or KeyNotFoundException or InvalidOperationException){return null;}
        }
        var policyText=r.Policy==null?FormattableString.Invariant($"Biên nhận lịch sử · {r.Weights.First:0.##}% / {r.Weights.Second:0.##}%"):$"v{r.Policy.Definition.Version} · "+string.Join(" + ",r.Policy.Definition.Parts.Select(p=>FormattableString.Invariant($"{GradingText.Evaluator(p.Type)} {p.Weight:0.##}%")))+" · "+r.Policy.Definition.Reference;
        return new(module,id,student,slot.RoundId,log.LogId,log.CreatedAt,r.Final,policyText,ManagementSupport.Version(new{log.LogId,log.DetailDescription}));
    }
}
