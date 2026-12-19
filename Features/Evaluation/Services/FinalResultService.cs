using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Areas.Admin.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;
using Evaluation = global::DoAnTotNghiep.Models.Entities.Evaluation;

public sealed partial class FinalResultService(DoAnDbContext db, TimeProvider clock, FinalResultPolicy policy, IDataProtectionProvider protection,
    RoundGradingPolicyService? roundPolicies=null,ExecutionProgressService? progress=null,ThesisDefenseService? defenses=null)
{
    private const string Entity = "FinalResultPublication";
    private const string Published = "Result.Published.v1";
    private const string Withdrawn = "Result.Withdrawn.v1";
    private sealed record Confirmation(int Format, int Actor, string Module, int Id, string Version, string Key, DateTime ExpiresAt);
    private sealed record Receipt(int Format, string Module, int Id, int StudentId, string Key, ResultWeights Weights, [property: JsonRequired] decimal Final,
        IReadOnlyList<ResultComponent> Components, int RoundId = 0, int? GroupId = null, string? SourceVersion = null,
        AppliedGradePolicy? Policy=null,string? AppraisalVersion=null,string? DefenseVersion=null);
    private IDataProtector Protector => protection.CreateProtector("DoAnTotNghiep.FinalResults.Confirmation.v1");
    private static string Key(string module, int id) => module + ":" + id;
    private Task Admin(int userId) => GradingRules.AuthorizeAsync(db, new(userId, AppRoles.Admin), AppRoles.Admin);
    private static void Module(string module) => GradingRules.Require(module is "Internship" or "Thesis", "Học phần không hợp lệ.", 400);

    private IQueryable<FinalResultSlot> Slots(string module)
    {
        if (module == "Internship")
        {
        var regular = db.InternshipPlacements.AsNoTracking().Select(p => new FinalResultSlot {
            Module="Internship", Id=p.PlacementId, StudentId=p.StudentId, Code=p.Student.StudentCode, Name=p.Student.StudentNavigation.FullName,
            Round=p.InternshipRound.RoundName, RoundId=p.InternshipRoundId, DepartmentId=p.InternshipRound.DepartmentId, GroupId=null,
            AssignmentRevision=db.AuditLogs.Where(l => l.EntityName=="InternshipPlacement" && l.EntityId==p.PlacementId.ToString() && l.ActionType=="Internship.LecturerAssigned").Max(l => (long?)l.LogId) ?? 0,
            Subject=p.Company == null ? p.ExternalCompanyName ?? "Thực tập" : p.Company.CompanyName, FirstEvaluator=p.Company==null?null:(int?)p.Company.CompanyNavigation.UserId, SecondEvaluator=p.SupervisorLecturerId,
            Eligible=(p.Status == "Active" || p.Status == "Completed") && p.Student.StudentNavigation.IsActive && p.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student) &&
            p.Student.Class.Major.DepartmentId==p.InternshipRound.DepartmentId && p.SupervisorLecturer!.DepartmentId==p.InternshipRound.DepartmentId &&
            p.CompanyId != null && p.SupervisorLecturerId != null && p.Company!.CompanyNavigation.UserId != p.StudentId && p.SupervisorLecturerId != p.StudentId &&
            p.Company!.VerificationStatus == "Approved" && p.Company.CompanyNavigation.IsActive && p.Company.CompanyNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer) &&
            p.SupervisorLecturer!.LecturerNavigation.IsActive && p.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer),
            StoredScore=p.FinalScore, Context=p.Status,SecondEvaluatorName=p.SupervisorLecturer==null?null:p.SupervisorLecturer.LecturerNavigation.FullName,
            ExternalEnterpriseEvaluationId = null });
        if (!db.SelfFoundTrialEnabled) return regular;
        var approved = db.SelfFoundInternshipRequests.AsNoTracking().Where(r => r.Status == "Approved" && r.PlacementId != null);
        var outside = from request in approved
                      join p in db.InternshipPlacements.AsNoTracking() on request.PlacementId equals (int?)p.PlacementId
                      let card = db.SelfFoundInternshipEvents.Where(e => e.RequestId == request.Id &&
                          e.Kind == "AssessmentRecorded" && e.EvaluationId != null).OrderByDescending(e => e.Id).FirstOrDefault()
                      select new FinalResultSlot
                      {
                          Module = "Internship", Id = p.PlacementId, StudentId = p.StudentId, Code = p.Student.StudentCode,
                          Name = p.Student.StudentNavigation.FullName, Round = p.InternshipRound.RoundName, RoundId = p.InternshipRoundId,
                          DepartmentId = p.InternshipRound.DepartmentId, GroupId = null,
                          AssignmentRevision = db.AuditLogs.Where(l => l.EntityName == "InternshipPlacement" && l.EntityId == p.PlacementId.ToString() &&
                              l.ActionType == "Internship.LecturerAssigned").Max(l => (long?)l.LogId) ?? 0,
                          Subject = request.CompanyName, FirstEvaluator = card == null ? null : (int?)card.ActorId,
                          SecondEvaluator = p.SupervisorLecturerId, ExternalEnterpriseEvaluationId = card == null ? null : card.EvaluationId,
                          Eligible = (p.Status == "Active" || p.Status == "Completed") && p.CompanyId == null && p.Student.StudentNavigation.IsActive &&
                              p.Student.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) &&
                              p.Student.Class.Major.DepartmentId == p.InternshipRound.DepartmentId && p.SupervisorLecturerId != null &&
                              p.SupervisorLecturerId != p.StudentId && p.SupervisorLecturer!.DepartmentId == p.InternshipRound.DepartmentId &&
                              p.SupervisorLecturer.LecturerNavigation.IsActive && p.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer),
                          StoredScore = p.FinalScore, Context = p.Status,
                          SecondEvaluatorName = p.SupervisorLecturer == null ? null : p.SupervisorLecturer.LecturerNavigation.FullName
                      };
        return regular.Where(p => !approved.Any(r => r.PlacementId == p.Id)).Concat(outside);
        }
        return db.ThesisGroupMembers.AsNoTracking().Where(m => m.MemberStatus == "Active").Select(m => new FinalResultSlot {
            Module="Thesis",Id=m.GroupMemberId,StudentId=m.StudentId,Code=m.Student.StudentCode,Name=m.Student.StudentNavigation.FullName,
            Round=m.ThesisGroup.ThesisRound.RoundName,RoundId=m.ThesisRoundId,DepartmentId=m.ThesisGroup.ThesisRound.DepartmentId,GroupId=m.GroupId,
            RegistrationId=m.ThesisGroup.ThesisRegistrations.Where(r => r.Status=="Approved").Select(r => (int?)r.RegistrationId).Max(),
            AssignmentRevision=db.AuditLogs.Where(l => l.EntityName=="ThesisGroup" && l.EntityId==m.GroupId.ToString() &&
                (l.ActionType=="Thesis.TopicAssigned" || l.ActionType=="Thesis.AutoTopicAssigned" || l.ActionType=="Thesis.LecturersAssigned")).Max(l => (long?)l.LogId) ?? 0,
            Subject=m.ThesisGroup.GroupName,FirstEvaluator=m.ThesisGroup.SupervisorLecturerId,SecondEvaluator=m.ThesisGroup.ReviewerLecturerId,
            Eligible=m.Student.StudentNavigation.IsActive && m.Student.StudentNavigation.UserRoles.Any(r=>r.Role.RoleCode==AppRoles.Student) &&
            m.Student.Class.Major.DepartmentId==m.ThesisGroup.ThesisRound.DepartmentId &&
            m.ThesisGroup.SupervisorLecturer!.DepartmentId==m.ThesisGroup.ThesisRound.DepartmentId && m.ThesisGroup.ReviewerLecturer!.DepartmentId==m.ThesisGroup.ThesisRound.DepartmentId &&
            m.ThesisGroup.Status != "Forming" && m.ThesisGroup.SupervisorLecturerId != null && m.ThesisGroup.ReviewerLecturerId != null && m.ThesisGroup.SupervisorLecturerId != m.ThesisGroup.ReviewerLecturerId &&
            m.ThesisGroup.ThesisRegistrations.Count(r => r.Status == "Approved" && r.ThesisRoundId == m.ThesisRoundId && r.ThesisTopic.ThesisRoundId == m.ThesisRoundId) == 1 &&
            m.ThesisGroup.SupervisorLecturer!.LecturerNavigation.IsActive && m.ThesisGroup.ReviewerLecturer!.LecturerNavigation.IsActive &&
            m.ThesisGroup.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer) &&
            m.ThesisGroup.ReviewerLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer) &&
            !m.ThesisGroup.ThesisGroupMembers.Any(x => x.MemberStatus == "Active" && (x.StudentId == m.ThesisGroup.SupervisorLecturerId || x.StudentId == m.ThesisGroup.ReviewerLecturerId)),
            StoredScore=m.FinalIndividualScore,Context=m.ThesisGroup.Status });
    }

    private static bool Valid(ResultComponent c)
    {
        try {
            var criteria = c.Criteria.Select(r => new RubricCriterionRow(r.Id, r.Name, r.Max, r.Weight, r.Order)).ToArray();
            GradingRules.ValidateCriteria(criteria);
            if (criteria.Length != c.CriteriaCount || criteria.Select(r => r.Id).Distinct().Count() != criteria.Length || c.Criteria.Any(r => r.Score < 0 || r.Score > r.Max || !GradingRules.Precision(r.Score))) return false;
            return c.Total is >= 0 and <= 10 && GradingRules.Total(criteria, c.Criteria.Select(r => new EvaluationScoreForm {CriteriaId=r.Id,Score=r.Score}).ToArray()) == c.Total;
        } catch (GradingRuleException) { return false; }
    }
    private IQueryable<ResultComponent> Evidence(IQueryable<Evaluation> query) => query.Select(e => new ResultComponent(e.EvaluationId,
        e.Template.EvaluatorType, e.EvaluationTarget, e.EvaluatorUserId, e.EvaluatorUser.FullName, e.Template.TemplateName, e.TotalScore,
        e.GeneralComment, e.EvaluatedAt, e.EvaluationScores.OrderBy(s => s.RubricCriterion.OrderIndex).ThenBy(s => s.CriteriaId)
            .Select(s => new ResultCriterion(s.CriteriaId, s.RubricCriterion.CriteriaName, s.RubricCriterion.MaxScore, s.RubricCriterion.WeightPercent,
                s.RubricCriterion.OrderIndex, s.Score, s.Note)).ToList(), e.InternshipPlacementId,e.ThesisGroupId,e.StudentId,e.Template.RubricCriteria.Count){EvidenceFileUrl=db.Stage3Enabled?e.EvidenceFileUrl:null,DefenseScheduleId=db.Stage3Enabled?e.DefenseScheduleId:null,ThesisEnterpriseAssignmentId=db.Stage3Enabled?e.ThesisEnterpriseAssignmentId:null});

    private async Task<AuditLog?> Last(string module, int id)
    {
        var key = Key(module, id);
        return await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.EntityId == key).OrderByDescending(l => l.LogId).FirstOrDefaultAsync();
    }
    private static string SourceVersion(FinalResultSlot slot, IReadOnlyList<ResultComponent> components) => ManagementSupport.Version(new {
        slot.Module, slot.Id, slot.StudentId, slot.RoundId, slot.GroupId, slot.DepartmentId, slot.RegistrationId, slot.AssignmentRevision,
        slot.FirstEvaluator, slot.SecondEvaluator, Components = components
    });
    private static Receipt? Parse(AuditLog? log, FinalResultSlot slot, IReadOnlyList<ResultComponent> evidence)
    {
        if (log?.ActionType != Published || log.ActorUserId is null or <= 0 || log.EntityId != Key(slot.Module, slot.Id) || !slot.Eligible) return null;
        try {
            var r = JsonSerializer.Deserialize<Receipt>(log.DetailDescription ?? "");
            // v1 receipts did not bind the round or source revision. Keep their history, but require Admin review/withdrawal before reissuing.
            if (r is null || r.Format is not (2 or 3) || r.Module != slot.Module || r.Id != slot.Id || r.StudentId != slot.StudentId ||
                r.RoundId != slot.RoundId || r.GroupId != slot.GroupId || !Guid.TryParseExact(r.Key, "N", out _) || !r.Weights.Valid || r.Components.Count != 2 ||
                r.Components.Select(c => c.EvaluationId).Distinct().Count() != 2 || r.Components.Any(c => !Valid(c)) ||
                FinalResultPolicy.Total(r.Weights, r.Components[0].Total, r.Components[1].Total) != r.Final || r.Final != slot.StoredScore) return null;
            var selected = SelectComponents(slot, evidence, out var reason);
            return reason is null && r.SourceVersion == SourceVersion(slot, selected) &&
                r.SourceVersion == SourceVersion(slot, r.Components) ? r : null;
        } catch (Exception e) when (e is JsonException or NullReferenceException or ArgumentException or OverflowException) { return null; }
    }

    public async Task<FinalResultCalculation> CalculateAsync(int admin, string module, int id)
    {
        await Admin(admin); Module(module);
        var slot = await Slots(module).SingleOrDefaultAsync(s => s.Id == id);
        GradingRules.Require(slot is not null, "Không tìm thấy đối tượng tổng hợp điểm.", 404);
        return await Build(slot!,await Last(module,id),await LoadEvidence([slot!]));
    }
    private sealed record InternshipReadBatch(
        IReadOnlyDictionary<int,AppliedGradePolicy?> Policies,
        IReadOnlyDictionary<int,Features.Shared.ViewModels.ExecutionRow> Appraisals);
    internal async Task<IReadOnlyDictionary<int,FinalResultCalculation>> CalculateInternshipsAsync(int admin,IReadOnlyCollection<int> ids)
    {
        await Admin(admin);
        var slots=new List<FinalResultSlot>();
        foreach(var chunk in ids.Distinct().Chunk(500))slots.AddRange(await Slots("Internship").Where(s=>chunk.Contains(s.Id)).ToArrayAsync());
        GradingRules.Require(slots.Count==ids.Distinct().Count(),"Không tìm thấy đối tượng tổng hợp điểm.",404);
        var policies=new Dictionary<int,AppliedGradePolicy?>();
        foreach(var round in slots.Select(s=>s.RoundId).Distinct())policies[round]=roundPolicies==null?null:await roundPolicies.ReadAsync(round);
        var appraisals=db.Stage3Enabled&&progress!=null&&slots.Count>0
            ?(await progress.InternshipGradingRowsAsync(admin,ids)).Where(r=>r.Id>0).ToDictionary(r=>r.Id)
            :new Dictionary<int,Features.Shared.ViewModels.ExecutionRow>();
        var batch=new InternshipReadBatch(policies,appraisals);
        var evidence=await LoadEvidence(slots);var logs=await LastMany(slots);
        var rows=new Dictionary<int,FinalResultCalculation>();
        foreach(var slot in slots)rows.Add(slot.Id,await Build(slot,logs.GetValueOrDefault(Key(slot.Module,slot.Id)),evidence,batch));
        return rows;
    }
    private Task<Features.Shared.ViewModels.ExecutionRow> InternshipAppraisal(FinalResultSlot slot,InternshipReadBatch? batch)
    {
        if(batch==null)return progress!.DetailsAsync("Internship",slot.Id,slot.StudentId,"Student");
        if(batch.Appraisals.TryGetValue(slot.Id,out var row))return Task.FromResult(row);
        throw new Features.Internship.Services.InternshipRuleException("Không tìm thấy hồ sơ chính thức trong phạm vi được giao.",404);
    }
    private async Task<ResultComponent[]> LoadEvidence(IReadOnlyCollection<FinalResultSlot> slots)
    {
        if (slots.Count == 0) return [];
        var placements=slots.Where(s=>s.Module=="Internship").Select(s=>s.Id).ToArray();
        var groups=slots.Where(s=>s.Module=="Thesis").Select(s=>s.GroupId!.Value).Distinct().ToArray();
        var students=slots.Select(s=>s.StudentId).Distinct().ToArray();
        var query=db.Evaluations.AsNoTracking();
        if(db.Stage3Enabled)query=query.Where(e=>!db.Evaluations.Any(n=>n.SupersedesEvaluationId==e.EvaluationId));
        var cards = await Evidence(query.Where(e=>
            e.Template.ModuleType=="Internship" && e.InternshipPlacementId!=null && placements.Contains(e.InternshipPlacementId.Value) ||
            e.Template.ModuleType=="Thesis" && e.ThesisGroupId!=null && groups.Contains(e.ThesisGroupId.Value) && (e.StudentId==null || students.Contains(e.StudentId.Value)))).ToArrayAsync();
        if (db.SelfFoundTrialEnabled)
        {
            var signed = slots.Where(s => s.ExternalEnterpriseEvaluationId.HasValue).Select(s => s.ExternalEnterpriseEvaluationId!.Value).ToHashSet();
            for (var i = 0; i < cards.Length; i++)
                if (signed.Contains(cards[i].EvaluationId)) cards[i] = cards[i] with { Evaluator = "Phiếu doanh nghiệp ngoài · Admin nhập hộ: " + cards[i].Evaluator };
        }
        return cards;
    }
    private static IReadOnlyList<ResultComponent> SelectComponents(FinalResultSlot s, IReadOnlyList<ResultComponent> evidence, out string? reason)
    {
        var module=s.Module; var components = new List<ResultComponent>();
        reason = s.Eligible ? null : "Chưa đủ phân công hoặc trạng thái hợp lệ để tổng hợp điểm.";
        if (reason is null) {
            var all = evidence.Where(c=>module=="Internship" ? c.PlacementId==s.Id && c.GroupId==null && c.Target=="InternshipStudent" && c.StudentId==null :
                c.GroupId==s.GroupId && c.PlacementId==null && (c.Target=="ThesisGroup" && c.StudentId==null || c.Target=="ThesisIndividual" && c.StudentId==s.StudentId)).ToArray();
            var types = module == "Internship" ? new[] {"Enterprise","InternshipLecturer"} : new[] {"ThesisSupervisor","ThesisReviewer"};
            var graders = new[] {s.FirstEvaluator, s.SecondEvaluator};
            for (var i = 0; i < 2; i++) {
                var valid = all.Where(c => c.Type == types[i] && c.EvaluatorId == graders[i] &&
                    (i != 0 || s.ExternalEnterpriseEvaluationId == null ||
                        (c.EvaluationId == s.ExternalEnterpriseEvaluationId && c.EvidenceFileUrl != null)) && Valid(c)).ToArray();
                var individual = valid.Where(c => c.Target == "ThesisIndividual").ToArray();
                var chosen = individual.Length > 0 ? individual : valid;
                if (chosen.Length != 1) { reason ??= chosen.Length == 0 ? "Thiếu phiếu hợp lệ: " + GradingText.Evaluator(types[i]) + "." : "Có nhiều phiếu cùng thành phần; cần nhà trường đối chiếu trước khi tổng hợp."; continue; }
                components.Add(chosen[0]);
            }
        }
        return components;
    }
    private async Task<FinalResultCalculation> Build(FinalResultSlot s,AuditLog? log,IReadOnlyList<ResultComponent> evidence,InternshipReadBatch? batch=null)
    {
        if(db.Stage3Enabled&&s.Module=="Thesis"&&roundPolicies!=null&&await roundPolicies.ReadAsync("Thesis",s.RoundId) is AppliedGradePolicy thesisPolicy)return await BuildThesis(s,log,evidence,thesisPolicy);
        var weights = policy.For(s.Module); var components = SelectComponents(s, evidence, out var reason);
        var applied=s.Module=="Internship"&&roundPolicies!=null?batch!=null?batch.Policies[s.RoundId]:await roundPolicies.ReadAsync(s.RoundId):null;
        if(applied!=null)weights=new(applied.Definition.Parts.Single(p=>p.Type=="Enterprise").Weight,applied.Definition.Parts.Single(p=>p.Type=="InternshipLecturer").Weight);
        var published=await ParseCurrent(log,s,evidence,batch);string? appraisalVersion=null;
        var eligibleForGrading=!db.Stage3Enabled||published!=null;
        if(published!=null){weights=published.Weights;applied=published.Policy;}
        if(db.Stage3Enabled&&s.Module=="Internship"&&published==null){
            if(progress==null)reason="Chưa tích hợp kiểm tra thẩm định GV-05.";
            else try{var row=await InternshipAppraisal(s,batch);appraisalVersion=row.Version;
                eligibleForGrading=row.Appraised;
                if(!row.Appraised)reason="Cần GVHD thẩm định hiện hành GV-05 trước tổng hợp/công bố.";
            }catch(Features.Internship.Services.InternshipRuleException){reason="Chưa đủ enrollment, tiếp nhận hoặc thẩm định chính thức GV-05.";}
        }
        if (!weights.Valid) reason = "Cấu hình tỷ lệ không hợp lệ; cần hai tỷ lệ dương có tổng 100%.";
        if(db.Stage3Enabled&&s.Module=="Thesis"&&published==null&&roundPolicies!=null&&!await roundPolicies.HasLegacyThesisHistoryAsync(s.RoundId))reason="Admin cần xác nhận chính sách ba thành phần cho đợt mới; không dùng 50/50 lịch sử.";
        if(db.Stage3Enabled&&s.Module=="Internship"&&applied==null&&published==null&&roundPolicies!=null&&!await roundPolicies.HasHistoryAsync(s.RoundId))reason="Admin cần xác nhận chính sách 50/50 cho đợt mới trước khi chấm điểm.";
        decimal? final = reason is null ? applied!=null
            ? applied.Definition.Total(components.ToDictionary(c=>c.Type,c=>c.Total))
            : FinalResultPolicy.Total(weights, components[0].Total, components[1].Total) : null;
        var revision = log?.LogId ?? 0;
        return new(s, weights, components, final, reason, ManagementSupport.Version(new {Slot=s,Weights=weights,Components=components,Revision=revision,Policy=applied,Appraisal=appraisalVersion}), revision,
            published is not null, log is not null && log.ActionType != Withdrawn){Policy=applied,AppraisalVersion=appraisalVersion,EligibleForGrading=eligibleForGrading&&s.Eligible};
    }

    public async Task<FinalResultPage> PageAsync(int admin, FinalResultFilter filter)
    {
        await Admin(admin); Module(filter.Module);
        filter.Search = ManagementSupport.Clean(filter.Search); if (filter.Search?.Length > 150) filter.Search = filter.Search[..150];
        GradingRules.Require(filter.DepartmentId is null or > 0, "Khoa không hợp lệ.");
        GradingRules.Require(filter.DepartmentId is null || await db.Departments.AnyAsync(d => d.DepartmentId == filter.DepartmentId), "Không tìm thấy khoa.");
        var query = Slots(filter.Module);
        if(filter.RoundId.HasValue)query=query.Where(s=>s.RoundId==filter.RoundId);
        if (filter.DepartmentId is int department) query = query.Where(s => s.DepartmentId == department);
        if (filter.Search is string search) query = query.Where(s => s.Name.Contains(search) || s.Code.Contains(search) || s.Round.Contains(search));
        var total = await query.CountAsync(); filter.Page = Math.Clamp(filter.Page, 1, Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1));
        var slots = await query.OrderByDescending(s => s.Id).Skip((filter.Page - 1) * 20).Take(20).ToArrayAsync();
        var evidence=await LoadEvidence(slots); var logs=await LastMany(slots);
        var rows=new List<FinalResultCalculation>();foreach(var s in slots)rows.Add(await Build(s,logs.GetValueOrDefault(Key(s.Module,s.Id)),evidence));
        var departments = await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).Select(d => new ReportChoice(d.DepartmentId, d.DepartmentName)).ToArrayAsync();
        return new(filter, rows, departments, total);
    }

    public async Task<ResultPreview> PreviewAsync(int admin, string module, int id)
    {
        var result = await CalculateAsync(admin, module, id);
        var expires = clock.GetUtcNow().UtcDateTime.AddMinutes(30);
        var key=Key(module,id);
        var logs=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==Entity && l.EntityId==key).OrderByDescending(l=>l.LogId).Take(20)
            .Select(l=>new {l.ActionType,l.DetailDescription,l.CreatedAt,Actor=l.ActorUser==null?"Tài khoản không còn tồn tại":l.ActorUser.FullName}).ToArrayAsync();
        var history=logs.Select(l=> {
            decimal? final=null;string? reason=null;
            try {
                if(l.ActionType==Published) {var receipt=JsonSerializer.Deserialize<Receipt>(l.DetailDescription??"");if(receipt is {Format:1 or 2 or 3 or 4} && receipt.Module==module && receipt.Id==id && receipt.StudentId==result.Slot.StudentId)final=receipt.Final;}
                else if(l.ActionType==Withdrawn) {using var doc=JsonDocument.Parse(l.DetailDescription??"");if(doc.RootElement.TryGetProperty("Reason",out var text))reason=text.GetString();}
            } catch(Exception e) when(e is JsonException or InvalidOperationException) { }
            return new ResultPublicationHistory(l.CreatedAt,l.Actor,l.ActionType==Published?"Công bố":l.ActionType==Withdrawn?"Thu hồi":"Cần đối chiếu biên nhận",final,reason);
        }).ToArray();
        if (!result.Ready || result.RequiresWithdrawal) return new(result,"",expires,history);
        return new(result, Protector.Protect(JsonSerializer.Serialize(new Confirmation(1,admin,module,id,result.Version,Guid.NewGuid().ToString("N"),expires))), expires,history);
    }
    public Task<bool> PublishAsync(int admin,string module,int id,string token)=>PublishInternal(admin,module,id,token,true);
    private async Task<bool> PublishInternal(int admin, string module, int id, string token,bool ownTransaction)
    {
        await Admin(admin); Module(module); Confirmation? prepared;
        try { prepared = JsonSerializer.Deserialize<Confirmation>(Protector.Unprotect(token)); }
        catch (Exception e) when (e is CryptographicException or JsonException or ArgumentException) { throw new GradingRuleException("Bản xem trước không hợp lệ; hãy mở lại."); }
        GradingRules.Require(prepared is {Format:1} && prepared.Actor == admin && prepared.Module == module && prepared.Id == id, "Bản xem trước không thuộc thao tác hiện tại.", 403);
        var p = prepared!;
        await using var tx = ownTransaction?await db.Database.BeginTransactionAsync(IsolationLevel.Serializable):null;
        await ManagementSupport.LockAsync(db); await LockSlot(module,id);
        var key = Key(module,id);
        var prior = await db.AuditLogs.AsNoTracking().Where(l => l.EntityName == Entity && l.EntityId == key && l.ActionType == Published && l.DetailDescription!.Contains(p.Key)).ToArrayAsync();
        if (prior.Any(l => HasKey(l,p.Key))) { if(tx!=null)await tx.CommitAsync(); return false; }
        GradingRules.Require(clock.GetUtcNow().UtcDateTime <= p.ExpiresAt, "Bản xem trước đã hết hạn; hãy mở lại.", 409);
        var current = await CalculateAsync(admin,module,id); GradingRules.Current(p.Version,current.Version);
        GradingRules.Require(!current.RequiresWithdrawal, "Phải thu hồi công bố hiện tại và đối chiếu lại trước khi công bố mới.", 409);
        GradingRules.Require(current.Ready, current.Reason ?? "Chưa đủ phiếu.");
        await StoreScore(module,id,current.Final);
        var now = clock.GetUtcNow().UtcDateTime;
        db.AuditLogs.Add(new() {ActorUserId=admin,EntityName=Entity,EntityId=key,ActionType=Published,CreatedAt=now,
            DetailDescription=JsonSerializer.Serialize(new Receipt(current.Policy==null?2:current.Policy.Definition.Module=="Thesis"?4:3,module,id,current.Slot.StudentId,p.Key,current.Weights,current.Final!.Value,current.Components,
                current.Slot.RoundId,current.Slot.GroupId,SourceVersion(current.Slot,current.Components),current.Policy,current.AppraisalVersion,current.DefenseVersion))});
        NotificationWriter.Add(db,now,[current.Slot.StudentId],"Kết quả đánh giá đã được công bố","Nhà trường đã xác nhận kết quả của bạn. Mở trang kết quả để xem điểm cuối và "+(current.Policy?.Definition.Module=="Thesis"?"ba thành phần đã được xác nhận.":"hai phiếu thành phần."),"/Student/Results");
        await db.SaveChangesAsync(); if(tx!=null)await tx.CommitAsync(); return true;
    }
    private async Task StoreScore(string module, int id, decimal? score)
    {
        // Force this property to be saved even if a direct caller tracked an older value before acquiring the lock.
        if (module == "Internship") {
            var placement = (await db.InternshipPlacements.FindAsync(id))!;
            placement.FinalScore = score; db.Entry(placement).Property(p => p.FinalScore).IsModified = true;
        } else {
            var member = (await db.ThesisGroupMembers.FindAsync(id))!;
            member.FinalIndividualScore = score; db.Entry(member).Property(m => m.FinalIndividualScore).IsModified = true;
        }
    }
    private static bool HasKey(AuditLog log, string key)
    {
        try { return JsonSerializer.Deserialize<Receipt>(log.DetailDescription ?? "")?.Key == key; }
        catch (JsonException) { return false; }
    }
    private async Task LockSlot(string module,int id)
    {
        if (!db.Database.IsSqlServer()) return;
        if (module == "Internship") await db.Database.ExecuteSqlInterpolatedAsync($"SELECT PlacementId FROM dbo.InternshipPlacements WITH (UPDLOCK, HOLDLOCK) WHERE PlacementId={id}");
        else {
            var group = await db.ThesisGroupMembers.Where(m => m.GroupMemberId == id).Select(m => m.GroupId).SingleOrDefaultAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT GroupId FROM dbo.ThesisGroups WITH (UPDLOCK, HOLDLOCK) WHERE GroupId={group}");
        }
    }
    public async Task WithdrawAsync(int admin,string module,int id,ResultWithdrawal form)
    {
        await Admin(admin); Module(module); GradingRules.Validate(form);
        GradingRules.Require(!string.IsNullOrWhiteSpace(form.Reason),"Nhập lý do thu hồi công bố.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ManagementSupport.LockAsync(db); await LockSlot(module,id);
        var result = await CalculateAsync(admin,module,id); GradingRules.Current(form.Version,result.Version);
        GradingRules.Require(result.RequiresWithdrawal,"Kết quả hiện chưa có công bố cần thu hồi.",409);
        var now=clock.GetUtcNow().UtcDateTime;
        // Preserve the previous value in history, and remove the current value atomically. A lost withdrawal audit must not revive an old receipt.
        await StoreScore(module,id,null);
        db.AuditLogs.Add(new() {ActorUserId=admin,EntityName=Entity,EntityId=Key(module,id),ActionType=Withdrawn,CreatedAt=now,
            DetailDescription=JsonSerializer.Serialize(new {Format=2,Previous=result.Revision,PreviousScore=result.Slot.StoredScore,
                StudentId=result.Slot.StudentId,RoundId=result.Slot.RoundId,Reason=form.Reason.Trim()})});
        NotificationWriter.Add(db,now,[result.Slot.StudentId],"Công bố kết quả đã được thu hồi","Nhà trường đang đối chiếu lại kết quả. Vui lòng theo dõi thông báo công bố tiếp theo.","/Student/Results");
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<PublishedResult?> StudentAsync(int student,string module,int id)
    {
        await GradingRules.AuthorizeAsync(db,new(student,AppRoles.Student),AppRoles.Student); Module(module);
        var slot=await Slots(module).SingleOrDefaultAsync(s=>s.Id==id && s.StudentId==student);
        if (slot is null) return null;
        var log=await Last(module,id); var receipt=await ParseCurrent(log,slot,await LoadEvidence([slot]));
        if(receipt is null) return null;
        return new(module,id,slot.Code,slot.Name,slot.Round,slot.Subject,receipt.Final,receipt.Weights,log!.CreatedAt,receipt.Components){Policy=receipt.Policy?.Definition};
    }
    public async Task<IReadOnlyList<PublishedResult>> StudentListAsync(int student)
    {
        await GradingRules.AuthorizeAsync(db,new(student,AppRoles.Student),AppRoles.Student);
        var slots=new List<FinalResultSlot>();
        foreach(var module in new[] {"Internship","Thesis"}) {
            slots.AddRange(await Slots(module).Where(s=>s.StudentId==student && s.StoredScore!=null).ToArrayAsync());
        }
        var logs=await LastMany(slots); var evidence=await LoadEvidence(slots); var results=new List<PublishedResult>();
        foreach(var slot in slots) {
            var log=logs.GetValueOrDefault(Key(slot.Module,slot.Id)); var receipt=await ParseCurrent(log,slot,evidence);
            if(receipt is not null) results.Add(new(slot.Module,slot.Id,slot.Code,slot.Name,slot.Round,slot.Subject,receipt.Final,receipt.Weights,log!.CreatedAt,receipt.Components){Policy=receipt.Policy?.Definition});
        }
        return results.OrderByDescending(r=>r.PublishedAt).ToArray();
    }
    private async Task<Dictionary<string,AuditLog>> LastMany(IEnumerable<FinalResultSlot> slots)
    {
        var result=new Dictionary<string,AuditLog>();
        foreach(var keys in slots.Select(s=>Key(s.Module,s.Id)).Distinct().Chunk(500)) {
            var logs=await db.AuditLogs.AsNoTracking().Where(l=>l.EntityName==Entity && keys.Contains(l.EntityId!) &&
                !db.AuditLogs.Any(n=>n.EntityName==Entity && n.EntityId==l.EntityId && n.LogId>l.LogId)).ToArrayAsync();
            foreach(var log in logs) result.Add(log.EntityId!,log);
        }
        return result;
    }
    private async Task<Receipt?> ParseCurrent(AuditLog? log,FinalResultSlot slot,IReadOnlyList<ResultComponent> evidence,InternshipReadBatch? batch=null)
    {
        if(db.Stage3Enabled&&slot.Module=="Thesis"){
            Receipt? candidate=null;try{candidate=JsonSerializer.Deserialize<Receipt>(log?.DetailDescription??"");}catch(JsonException){}
            if(candidate?.Format==4){var applied=roundPolicies==null?null:await roundPolicies.ReadAsync("Thesis",slot.RoundId);if(applied==null)return null;var source=await ThesisSource(slot,evidence,applied);return ParseThesis(log,source,applied);}
        }
        var r=Parse(log,slot,evidence);if(r==null||r.Format==2)return r;
        if(r.Policy==null||!r.Policy.Definition.Valid||r.Policy.RoundId!=slot.RoundId||r.Policy.Definition.Module!=slot.Module||roundPolicies==null)return null;
        var current=batch!=null?batch.Policies[slot.RoundId]:await roundPolicies.ReadAsync(slot.RoundId);
        if(current==null||JsonSerializer.Serialize(current)!=JsonSerializer.Serialize(r.Policy)||r.Weights.First!=r.Policy.Definition.Parts.Single(p=>p.Type=="Enterprise").Weight||r.Weights.Second!=r.Policy.Definition.Parts.Single(p=>p.Type=="InternshipLecturer").Weight)return null;
        if(progress==null)return null;
        try{var row=await InternshipAppraisal(slot,batch);return row.Appraised&&row.Version==r.AppraisalVersion?r:null;}
        catch(Features.Internship.Services.InternshipRuleException){return null;}
    }
}
