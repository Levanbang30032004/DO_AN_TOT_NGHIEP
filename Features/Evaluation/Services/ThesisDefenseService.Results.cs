using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using EvaluationEntity=DoAnTotNghiep.Models.Entities.Evaluation;
namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class ThesisDefenseService
{
    private static string CouncilKey(int schedule,int student)=>schedule+":"+student;
    private async Task<AuditLog?> LastCouncil(int schedule,int student){var key=CouncilKey(schedule,student);return await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==CouncilEntity&&l.EntityId==key).OrderByDescending(l=>l.LogId).FirstOrDefaultAsync();}
    private static EvaluationEntity[] CouncilCards(DefenseState s,IReadOnlyList<EvaluationEntity> cards)=>cards.Where(e=>e.Template.ModuleType=="Thesis"&&e.Template.EvaluatorType=="DefenseCouncil"&&e.DefenseScheduleId==s.Schedule?.ScheduleId&&e.EvaluationTarget=="ThesisIndividual"&&s.Schedule!.Council.Members.Any(m=>m.LecturerId==e.EvaluatorUserId&&m.IsActive)).OrderBy(e=>e.EvaluationId).ToArray();
    private static bool CompleteCouncil(DefenseState s,IReadOnlyList<EvaluationEntity> cards)
    {
        var required=s.Schedule?.Council.Members.Where(m=>m.IsActive&&m.RequiredToScore).ToArray()??[];return required.Length>0&&cards.All(ValidCard)&&required.All(m=>cards.Count(e=>e.EvaluatorUserId==m.LecturerId)==1)&&cards.Select(e=>e.EvaluatorUserId).Distinct().Count()==cards.Count;
    }
    private static string CouncilSnapshot(DefenseState s,int student,IReadOnlyList<EvaluationEntity> cards)=>ManagementSupport.Version(new{Version=StudentVersion(s,student),Cards=cards.Select(e=>new{e.EvaluationId,e.TemplateId,e.EvaluatorUserId,e.StudentId,e.TotalScore,e.GeneralComment,e.EvidenceFileUrl,e.EvaluatedAt,Criteria=GradingRules.Rows(e.Template),Scores=e.EvaluationScores.OrderBy(r=>r.CriteriaId).Select(r=>new{r.CriteriaId,r.Score,r.Note})})});
    internal async Task<ConfirmedCouncilResult?> CouncilResultAsync(DefenseState s,int student)
    {
        if(s.Schedule?.Status!="Published"||!s.Eligible)return null;var log=await LastCouncil(s.Schedule.ScheduleId,student);if(log?.ActionType!="GV07.CouncilConfirmed")return null;
        try{var r=JsonSerializer.Deserialize<CouncilResultReceipt>(log.DetailDescription??"");if(r==null||r.ScheduleId!=s.Schedule.ScheduleId||r.StudentId!=student||r.Confirmer!=log.ActorUserId||r.Score<0||r.Score>10||!GradingRules.Precision(r.Score)||string.IsNullOrWhiteSpace(r.Minutes)||string.IsNullOrWhiteSpace(r.Reference)||string.IsNullOrWhiteSpace(r.Reason)||!s.Schedule.Council.Members.Any(m=>m.IsActive&&m.CanConfirm&&m.LecturerId==r.Confirmer))return null;
            if(!await db.Users.AnyAsync(u=>u.UserId==r.Confirmer&&u.IsActive&&u.UserRoles.Any(x=>x.Role.RoleCode==AppRoles.Lecturer)))return null;
            var cards=CouncilCards(s,await CardsAsync(s,student));return CompleteCouncil(s,cards)&&r.Snapshot==CouncilSnapshot(s,student,cards)&&r.Cards.SequenceEqual(cards.Select(e=>e.EvaluationId))?new(log.LogId,log.CreatedAt,r):null;
        }catch(Exception e)when(e is JsonException or ArgumentException or NullReferenceException){return null;}
    }
    public async Task<CouncilResultPage> CouncilPageAsync(int group,int student,GradingActor actor)
    {
        var s=await ScopedAsync(group,actor);GradingRules.Require(actor.Role==AppRoles.Lecturer&&s.Schedule?.Council.Members.Any(m=>m.IsActive&&m.CanConfirm&&m.LecturerId==actor.UserId)==true,"Chỉ thành viên được chỉ định xác nhận kết quả hội đồng.",403);GradingRules.Require(MemberOf(s,student),"Sinh viên không thuộc nhóm.",404);
        var cards=CouncilCards(s,await CardsAsync(s,student));var last=await LastCouncil(s.Schedule!.ScheduleId,student);var version=ManagementSupport.Version(new{Snapshot=CouncilSnapshot(s,student,cards),Last=last?.LogId});
        var name=s.Group.ThesisGroupMembers.Single(m=>m.StudentId==student).Student.StudentNavigation.FullName;
        return new(new(){GroupId=group,StudentId=student,Version=version},name,cards.Select(e=>new DefenseCard(e.EvaluationId,student,"DefenseCouncil",e.EvaluatorUserId,e.EvaluatorUser.FullName+" · "+s.Schedule.Council.Members.Single(m=>m.IsActive&&m.LecturerId==e.EvaluatorUserId).RoleLabel,e.TotalScore,e.GeneralComment,e.EvaluatorUserId==actor.UserId)).ToArray(),await CouncilResultAsync(s,student),s.Eligible&&s.Schedule.Status=="Published"&&Now>=s.Schedule.StartUtc&&CompleteCouncil(s,cards)){RequiresWithdrawal=last?.ActionType=="GV07.CouncilConfirmed",RequiredMembers=s.Schedule.Council.Members.Where(m=>m.IsActive&&m.RequiredToScore).Select(m=>m.Lecturer.LecturerNavigation.FullName+" · "+m.RoleLabel+(cards.Any(c=>c.EvaluatorUserId==m.LecturerId)?" · Đã có phiếu":" · Chưa có phiếu")).ToArray()};
    }
    public async Task ConfirmCouncilAsync(CouncilResultForm f,GradingActor actor)
    {
        GradingRules.Validate(f);GradingRules.Require(f.Confirm&&f.Score is >=0 and <=10&&GradingRules.Precision(f.Score.Value)&&f.Minutes!=null,"Cần điểm hội đồng 0–10, nguồn, diễn giải, biên bản PDF và xác nhận đã bảo vệ.");
        await Authorize(actor,AppRoles.Lecturer);string? key=null;
        try{
            key=await files.SaveAsync(f.Minutes!,"reports",10*1024*1024);
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);var page=await CouncilPageAsync(f.GroupId,f.StudentId,actor);GradingRules.Current(f.Version,page.Form.Version);GradingRules.Require(page.Complete&&!page.RequiresWithdrawal,"Thiếu phiếu bắt buộc/điều kiện hiện hành hoặc cần thu hồi biên nhận hội đồng trước.",409);await RequireUnpublished(f.GroupId,f.StudentId);
            var s=await StateAsync(f.GroupId);RequireSchedule(s,Now,true);var cards=CouncilCards(s,await CardsAsync(s,f.StudentId));var receipt=new CouncilResultReceipt(s.Schedule!.ScheduleId,f.StudentId,actor.UserId,f.Score!.Value,CouncilSnapshot(s,f.StudentId,cards),f.Reference.Trim(),f.Reason.Trim(),key,cards.Select(e=>e.EvaluationId).ToArray());
            db.AuditLogs.Add(new(){ActorUserId=actor.UserId,ActionType="GV07.CouncilConfirmed",EntityName=CouncilEntity,EntityId=CouncilKey(s.Schedule.ScheduleId,f.StudentId),CreatedAt=Now,DetailDescription=JsonSerializer.Serialize(receipt)});await db.SaveChangesAsync();await tx.CommitAsync();
        }catch{if(key!=null)try{if(!await db.AuditLogs.AsNoTracking().AnyAsync(l=>l.EntityName==CouncilEntity&&l.DetailDescription!.Contains(key)))files.DeleteOwned(key);}catch(System.Data.Common.DbException){}throw;}
    }
    public async Task WithdrawCouncilAsync(int group,int student,DefenseChangeForm f,GradingActor actor)
    {
        GradingRules.Validate(f);GradingRules.Require(f.Confirm,"Cần xác nhận thu hồi.");await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);await ManagementSupport.LockAsync(db);var page=await CouncilPageAsync(group,student,actor);GradingRules.Current(f.Version,page.Form.Version);GradingRules.Require(page.RequiresWithdrawal,"Chưa có biên nhận hội đồng cần thu hồi.",409);await RequireUnpublished(group,student);var s=await StateAsync(group);var last=await LastCouncil(s.Schedule!.ScheduleId,student);
        db.AuditLogs.Add(new(){ActorUserId=actor.UserId,ActionType="GV07.CouncilWithdrawn",EntityName=CouncilEntity,EntityId=CouncilKey(s.Schedule.ScheduleId,student),CreatedAt=Now,DetailDescription=JsonSerializer.Serialize(new{Previous=last!.LogId,f.Reason})});await db.SaveChangesAsync();await tx.CommitAsync();
    }
    internal async Task RequireCouncilWithdrawn(int group,int student)
    {
        var s=await StateAsync(group);var last=s.Schedule==null?null:await LastCouncil(s.Schedule.ScheduleId,student);GradingRules.Require(last==null||last.ActionType=="GV07.CouncilWithdrawn","Người có thẩm quyền phải thu hồi biên nhận hội đồng trước khi sửa phiếu thành viên.",409);
    }
}
