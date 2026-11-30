using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

public sealed partial class EvaluationService
{
    private async Task CheckProgress(int placement,int student)
    {
        if(!db.Stage3Enabled)return;
        var round=await db.InternshipPlacements.Where(p=>p.PlacementId==placement).Select(p=>p.InternshipRoundId).SingleAsync();
        await new RoundGradingPolicyService(db,clock).RequireForGradingAsync(round);
        GradingRules.Require(progress!=null,"Cần tích hợp thẩm định GV-05.",409);
        try{var row=await progress!.DetailsAsync("Internship",placement,student,AppRoles.Student);
            GradingRules.Require(row.Appraised,"Cần thẩm định GV-05 hiện hành trước xác nhận phiếu đánh giá.",409);
        }catch(InternshipRuleException){throw new GradingRuleException("Chưa có học vụ/phân công/tiếp nhận/thẩm định chính thức hợp lệ.",409);}
    }
    private async Task<string?> Summary(EvaluationSubject subject)
    {
        if(!db.Stage3Enabled||subject.Module!="Internship"||progress==null)return null;
        var p=await db.InternshipPlacements.AsNoTracking().Include(p=>p.Company).Include(p=>p.AllocationPosition).Include(p=>p.InternshipRound)
            .Include(p=>p.SupervisorLecturer).ThenInclude(l=>l!.LecturerNavigation).SingleAsync(p=>p.PlacementId==subject.Id);
        var row=await progress.DetailsAsync("Internship",p.PlacementId,p.StudentId,AppRoles.Student);
        return $"{p.Company?.CompanyName??p.ExternalCompanyName} · {p.AllocationPosition?.Title??"Vị trí theo hồ sơ"} · GVHD {p.SupervisorLecturer?.LecturerNavigation.FullName} · {p.InternshipRound.InternshipStart:dd/MM/yyyy}–{p.InternshipRound.InternshipEnd:dd/MM/yyyy} · Nhật ký thiếu {row.MissingDiaries}; nội dung chờ {row.Waiting}; cần sửa {row.Revisions}; {(row.Appraised?"đã thẩm định hiện hành":"chưa thẩm định")}.";
    }
    private async Task RequireWithdrawn(int placement)
    {
        var key="Internship:"+placement;
        var last=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName=="FinalResultPublication"&&l.EntityId==key).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();
        GradingRules.Require(last==null||last.ActionType=="Result.Withdrawn.v1","Admin phải thu hồi công bố trước khi điều chỉnh phiếu; không ghi đè lịch sử.",409);
    }
    public async Task<int> SaveAsync(EvaluationForm form,GradingActor actor)
    {
        string? key=null;
        try{
            if(form.Evidence!=null){
                GradingRules.Require(db.Stage3Enabled&&files!=null&&form.Target is "InternshipStudent" or "ThesisIndividual","Minh chứng mới áp dụng phiếu độc lập GV-06/GV-07.");
                await GradingRules.AuthorizeAsync(db,actor,AppRoles.Employer,AppRoles.Lecturer);
                try{key=await files!.SaveAsync(form.Evidence,"reports",10*1024*1024);}catch(InternshipRuleException e){throw new GradingRuleException(e.Message,e.Status);}
            }
            return await SaveCore(form,actor,key);
        }catch{
            if(key!=null)try{if(!await db.Evaluations.AsNoTracking().AnyAsync(e=>e.EvidenceFileUrl==key))files!.DeleteOwned(key);}catch(System.Data.Common.DbException){}
            db.ChangeTracker.Clear();throw;
        }
    }
    public async Task<EvaluationForm> RevisionFormAsync(int id,GradingActor actor)
    {
        await Authorize(actor);GradingRules.Require(db.Stage3Enabled,"Cần schema GV-06.",409);
        var e=await Visible(actor).Include(e=>e.Template).Include(e=>e.EvaluationScores).SingleOrDefaultAsync(e=>e.EvaluationId==id&&e.EvaluatorUserId==actor.UserId&&(e.EvaluationTarget=="InternshipStudent"||e.DefenseScheduleId!=null));
        GradingRules.Require(e!=null,"Không tìm thấy phiếu thực tập của bạn.",404);
        GradingRules.Require(!await db.Evaluations.AnyAsync(n=>n.SupersedesEvaluationId==id),"Phiếu đã có phiên bản mới.",409);
        if(e!.InternshipPlacementId.HasValue)await RequireWithdrawn(e.InternshipPlacementId.Value);else{await defenses!.RequireUnpublished(e.ThesisGroupId!.Value,e.StudentId!.Value);if(e.Template.EvaluatorType=="DefenseCouncil")await defenses.RequireCouncilWithdrawn(e.ThesisGroupId.Value,e.StudentId.Value);}
        var targetId=e.InternshipPlacementId??e.ThesisGroupId!.Value;var ctx=await ContextAsync(e.TemplateId,e.EvaluationTarget,targetId,e.StudentId,actor);
        return new(){TemplateId=e.TemplateId,Target=e.EvaluationTarget,TargetId=targetId,StudentId=e.StudentId,SupersedesEvaluationId=id,Context=ctx,Version=ctx.Version,
            GeneralComment=e.GeneralComment,ProgressSummary=await Summary(ctx.Subject),Scores=e.EvaluationScores.Select(s=>new EvaluationScoreForm{CriteriaId=s.CriteriaId,Score=s.Score,Note=s.Note}).ToList()};
    }
    public async Task<string?> EvidenceAsync(int id,GradingActor actor)
    {
        if(!db.Stage3Enabled)return null;
        await Authorize(actor);GradingRules.Require(await Visible(actor).AnyAsync(e=>e.EvaluationId==id)||defenses!=null&&await defenses.CanReadCouncilCardAsync(id,actor),"Không tìm thấy phiếu trong phạm vi.",404);
        return await db.Evaluations.Where(e=>e.EvaluationId==id).Select(e=>e.EvidenceFileUrl).SingleAsync();
    }
}
