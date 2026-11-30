using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.Data;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using DoAnTotNghiep.Features.Internship.Services;

namespace DoAnTotNghiep.Features.Evaluation.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;
using Evaluation = global::DoAnTotNghiep.Models.Entities.Evaluation;

public sealed partial class EvaluationService(DoAnDbContext db, TimeProvider clock,ExecutionProgressService? progress=null,PrivateInternshipFiles? files=null,ThesisDefenseService? defenses=null,RoundGradingPolicyService? policies=null)
{
    private Task Authorize(GradingActor actor) => GradingRules.AuthorizeAsync(db, actor, AppRoles.Admin, AppRoles.Lecturer, AppRoles.Employer);
    private IQueryable<Evaluation> Visible(GradingActor actor)
    {
        var query = db.Evaluations.AsNoTracking();
        if (actor.Role == AppRoles.Admin) return query;
        query = query.Where(e => e.EvaluatorUserId == actor.UserId);
        if(db.Stage3Enabled){
            var legacy=VisibleLegacy(query.Where(e=>e.DefenseScheduleId==null),actor);
            var modern=query.Where(e=>e.DefenseScheduleId!=null&&e.ThesisGroup!=null&&(
                actor.Role==AppRoles.Lecturer&&(e.Template.EvaluatorType=="ThesisSupervisor"&&e.ThesisGroup.SupervisorLecturerId==actor.UserId||e.Template.EvaluatorType=="DefenseCouncil"&&db.ThesisDefenseSchedules.Any(s=>s.ScheduleId==e.DefenseScheduleId&&s.Council.Members.Any(m=>m.IsActive&&m.LecturerId==actor.UserId)))||
                actor.Role==AppRoles.Employer&&e.Template.EvaluatorType=="ThesisEnterprise"&&db.ThesisEnterpriseAssignments.Any(a=>a.AssignmentId==e.ThesisEnterpriseAssignmentId&&a.Status=="Active"&&a.EmployerUserId==actor.UserId&&a.Company.EmployerUserId==actor.UserId)));
            // Keep the entity key on the outer query so Include(score rows)
            // remains translatable; unioning entity projections loses that key.
            var legacyIds=legacy.Select(e=>e.EvaluationId);var modernIds=modern.Select(e=>e.EvaluationId);
            return query.Where(e=>legacyIds.Contains(e.EvaluationId)||modernIds.Contains(e.EvaluationId));
        }
        return VisibleLegacy(query,actor);
    }
    private static IQueryable<Evaluation> VisibleLegacy(IQueryable<Evaluation> query,GradingActor actor)
    {
        if (actor.Role == AppRoles.Employer)
            return query.Where(e => e.EvaluationTarget == "InternshipStudent" && e.Template.EvaluatorType == "Enterprise" &&
                e.InternshipPlacement!.Company!.CompanyNavigation.UserId == actor.UserId && e.InternshipPlacement.StudentId != actor.UserId);
        if (actor.Role == AppRoles.Lecturer)
            return query.Where(e => e.EvaluationTarget == "InternshipStudent" && e.Template.EvaluatorType == "InternshipLecturer" &&
                e.InternshipPlacement!.SupervisorLecturerId == actor.UserId && e.InternshipPlacement.StudentId != actor.UserId ||
                (e.EvaluationTarget == "ThesisGroup" || e.EvaluationTarget == "ThesisIndividual") &&
                e.ThesisGroup!.SupervisorLecturerId != null && e.ThesisGroup.ReviewerLecturerId != null &&
                e.ThesisGroup.SupervisorLecturerId != e.ThesisGroup.ReviewerLecturerId &&
                !e.ThesisGroup.ThesisGroupMembers.Any(m => m.StudentId == actor.UserId && m.MemberStatus == "Active") &&
                (e.Template.EvaluatorType == "ThesisSupervisor" && e.ThesisGroup.SupervisorLecturerId == actor.UserId ||
                 e.Template.EvaluatorType == "ThesisReviewer" && e.ThesisGroup.ReviewerLecturerId == actor.UserId) &&
                (e.EvaluationTarget == "ThesisGroup" || e.ThesisGroup.ThesisGroupMembers.Any(m => m.StudentId == e.StudentId && m.MemberStatus == "Active")));
        return query.Where(e => false);
    }

    public async Task<EvaluationDashboard> ListAsync(GradingActor actor, string? search, string? tab, int page)
    {
        await Authorize(actor); search = ManagementSupport.Clean(search); if (search?.Length > 150) search = search[..150];
        tab = actor.Role == AppRoles.Admin || tab == "History" ? "History" : "Targets";
        if (tab == "History")
        {
            var query = Visible(actor);
            if (search is not null) query = query.Where(e => e.Template.TemplateName.Contains(search) ||
                e.InternshipPlacement != null && (e.InternshipPlacement.Student.StudentCode.Contains(search) || e.InternshipPlacement.Student.StudentNavigation.FullName.Contains(search)) ||
                e.ThesisGroup != null && e.ThesisGroup.GroupName.Contains(search));
            var total = await query.CountAsync(); page = Page(page, total);
            var rows = await query.OrderByDescending(e => e.EvaluationId).Skip((page - 1) * 20).Take(20).Select(e => new EvaluationHistoryRow(e.EvaluationId,
                e.EvaluationTarget == "InternshipStudent" ? e.InternshipPlacement!.Student.StudentNavigation.FullName :
                e.EvaluationTarget == "ThesisIndividual" ? e.Student!.StudentNavigation.FullName + " — " + e.ThesisGroup!.GroupName : e.ThesisGroup!.GroupName,
                e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRound.RoundName : e.ThesisGroup!.ThesisRound.RoundName,
                e.Template.TemplateName, e.Template.EvaluatorType, e.EvaluationTarget, e.TotalScore, e.EvaluatedAt)).ToListAsync();
            return new([], rows, total, page, tab, search);
        }
        // Scalar projections, SQL filtering/pagination; no per-row queries or collection Includes.
        var placements = db.InternshipPlacements.AsNoTracking().Where(p => (p.Status == "Active" || p.Status == "Completed") && p.StudentId != actor.UserId &&
            (actor.Role == AppRoles.Employer && p.Company!.CompanyNavigation.UserId == actor.UserId || actor.Role == AppRoles.Lecturer && p.SupervisorLecturerId == actor.UserId))
            .Select(p => new { Target = "InternshipStudent", Id = p.PlacementId, Name = p.Student.StudentNavigation.FullName, Code = p.Student.StudentCode,
                Round = p.InternshipRound.RoundName, EvaluatorType = actor.Role == AppRoles.Employer ? "Enterprise" : "InternshipLecturer" });
        var groups = db.ThesisGroups.AsNoTracking().Where(g => actor.Role == AppRoles.Lecturer && g.SupervisorLecturerId != null && g.ReviewerLecturerId != null &&
            g.SupervisorLecturerId != g.ReviewerLecturerId && (g.SupervisorLecturerId == actor.UserId || g.ReviewerLecturerId == actor.UserId) &&
            g.Status != "Forming" && g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active") && !g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active" && m.StudentId == actor.UserId))
            .Select(g => new { Target = "ThesisGroup", Id = g.GroupId, Name = g.GroupName, Code = "", Round = g.ThesisRound.RoundName,
                EvaluatorType = g.SupervisorLecturerId == actor.UserId ? "ThesisSupervisor" : "ThesisReviewer" });
        var cases = placements.Concat(groups);
        if (search is not null) cases = cases.Where(c => c.Name.Contains(search) || c.Code.Contains(search) || c.Round.Contains(search));
        var count = await cases.CountAsync(); page = Page(page, count);
        var result = await cases.OrderBy(c => c.Target).ThenByDescending(c => c.Id).Skip((page - 1) * 20).Take(20).ToListAsync();
        return new(result.Select(c => new EvaluationCaseRow(c.Target, c.Id, c.Name, c.Code, c.Round, c.EvaluatorType)).ToArray(), [], count, page, tab, search);
    }
    private static int Page(int page, int total) => Math.Clamp(page, 1, Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1));

    private async Task<EvaluationSubject> SubjectAsync(string target, int id, int? studentId, GradingActor actor,string? evaluatorType=null)
    {
        await GradingRules.AuthorizeAsync(db, actor, AppRoles.Lecturer, AppRoles.Employer);
        GradingRules.Require(id > 0 && target is "InternshipStudent" or "ThesisGroup" or "ThesisIndividual", "Đối tượng đánh giá không hợp lệ.");
        if (target == "InternshipStudent")
        {
            GradingRules.Require(studentId is null, "Sinh viên thực tập được xác định từ phân công, không nhận mã sinh viên gửi thêm.");
            var p = await db.InternshipPlacements.AsNoTracking().Where(p => p.PlacementId == id &&
                (actor.Role == AppRoles.Employer && p.Company!.CompanyNavigation.UserId == actor.UserId || actor.Role == AppRoles.Lecturer && p.SupervisorLecturerId == actor.UserId))
                .Select(p => new { p.PlacementId, p.StudentId, p.CompanyId, p.SupervisorLecturerId, p.Status,
                    Name = p.Student.StudentNavigation.FullName, Code = p.Student.StudentCode, Round = p.InternshipRound.RoundName, RoundStatus = p.InternshipRound.Status }).SingleOrDefaultAsync();
            GradingRules.Require(p is not null, "Không tìm thấy thực tập sinh thuộc phân công/đơn vị của bạn.", 404);
            GradingRules.Require(p!.StudentId != actor.UserId, "Không được tự chấm điểm cho chính mình.", 403);
            GradingRules.Require(p.Status is "Active" or "Completed", "Chỉ đánh giá phân công thực tập đang hoạt động hoặc đã hoàn thành.");
            await CheckProgress(id,p.StudentId);
            return new(target, id, null, p.Name, p.Code, p.Round, "Internship", actor.Role == AppRoles.Employer ? "Enterprise" : "InternshipLecturer", [],
                ManagementSupport.Version(new { Placement = p, Revision = await GradingRules.RevisionAsync(db, "InternshipPlacement", id) }));
        }
        if(db.Stage3Enabled){
            var round=await db.ThesisGroups.Where(g=>g.GroupId==id).Select(g=>(int?)g.ThesisRoundId).SingleOrDefaultAsync();GradingRules.Require(round.HasValue,"Không tìm thấy nhóm.",404);
            var applied=policies==null?null:await policies.ReadAsync("Thesis",round!.Value);
            if(applied!=null){GradingRules.Require(defenses!=null&&target=="ThesisIndividual","GV-07 chấm riêng từng sinh viên tại trang Hội đồng và đánh giá đồ án.",409);return await defenses!.SubjectAsync(id,studentId,actor,evaluatorType??"ThesisSupervisor");}
            GradingRules.Require(policies!=null&&await policies.HasLegacyThesisHistoryAsync(round.Value),"Admin cần xác nhận chính sách ba thành phần cho đợt mới; không dùng 50/50 lịch sử.",409);
            GradingRules.Require(evaluatorType is not ("ThesisEnterprise" or "DefenseCouncil"),"Đợt chưa áp dụng GV-07.",409);
        }
        GradingRules.Require(actor.Role == AppRoles.Lecturer, "Chỉ giảng viên được chấm khóa luận.", 403);
        GradingRules.Require(target == "ThesisIndividual" ? studentId is > 0 : studentId is null, "Đối tượng cá nhân/nhóm không hợp lệ.");
        var g = await db.ThesisGroups.AsNoTracking().Where(g => g.GroupId == id && (g.SupervisorLecturerId == actor.UserId || g.ReviewerLecturerId == actor.UserId))
            .Select(g => new { g.GroupId, g.GroupName, g.Status, g.SupervisorLecturerId, g.ReviewerLecturerId, Round = g.ThesisRound.RoundName, RoundStatus = g.ThesisRound.Status }).SingleOrDefaultAsync();
        GradingRules.Require(g is not null, "Không tìm thấy nhóm được phân công cho bạn.", 404);
        GradingRules.Require(g!.SupervisorLecturerId != null && g.ReviewerLecturerId != null && g.SupervisorLecturerId != g.ReviewerLecturerId,
            "Nhóm phải có giảng viên hướng dẫn và phản biện là hai người khác nhau.");
        GradingRules.Require(g.Status != "Forming", "Nhóm chưa được chốt để thực hiện khóa luận.");
        var members = await db.ThesisGroupMembers.AsNoTracking().Where(m => m.GroupId == id && m.MemberStatus == "Active")
            .OrderBy(m => m.StudentId).Select(m => new { m.StudentId, m.GroupMemberId, m.MemberRole, m.MemberStatus, m.JoinedAt,
                Name = m.Student.StudentNavigation.FullName, Code = m.Student.StudentCode }).ToListAsync();
        GradingRules.Require(members.Count > 0, "Nhóm không có thành viên hoạt động.");
        GradingRules.Require(members.All(m => m.StudentId != actor.UserId), "Không được tự chấm cho nhóm có chính mình tham gia.", 403);
        var member = studentId.HasValue ? members.SingleOrDefault(m => m.StudentId == studentId) : null;
        GradingRules.Require(target != "ThesisIndividual" || member is not null, "Sinh viên không phải thành viên hoạt động của nhóm.", 404);
        return new(target, id, studentId, member is null ? g.GroupName : member.Name + " — " + g.GroupName, member?.Code ?? "", g.Round, "Thesis",
            g.SupervisorLecturerId == actor.UserId ? "ThesisSupervisor" : "ThesisReviewer", members.Select(m => new EvaluationMember(m.StudentId, m.Name, m.Code)).ToArray(),
            ManagementSupport.Version(new { Group = g, Members = members, Revision = await GradingRules.RevisionAsync(db, "ThesisGroup", id) }));
    }
    private IQueryable<Evaluation> Slot(EvaluationSubject subject, int evaluator)
    {
        var q=db.Evaluations.Where(e => e.EvaluatorUserId == evaluator && e.EvaluationTarget == subject.Target &&
        e.Template.EvaluatorType == subject.EvaluatorType && (subject.Target == "InternshipStudent" ? e.InternshipPlacementId == subject.Id :
            e.ThesisGroupId == subject.Id && e.StudentId == subject.StudentId));
        if(db.Stage3Enabled&&subject.DefenseScheduleId.HasValue)q=q.Where(e=>e.DefenseScheduleId==subject.DefenseScheduleId&&e.ThesisEnterpriseAssignmentId==subject.ThesisEnterpriseAssignmentId);
        return db.Stage3Enabled?q.Where(e=>!db.Evaluations.Any(n=>n.SupersedesEvaluationId==e.EvaluationId)):q;
    }

    public async Task<EvaluationSelection> SelectAsync(string target, int id, int? studentId, GradingActor actor)
    {
        var subject = await SubjectAsync(target, id, studentId, actor);
        var templates = await db.RubricTemplates.AsNoTracking().Where(t => t.IsActive && t.ModuleType == subject.Module && t.EvaluatorType == subject.EvaluatorType)
            .OrderBy(t => t.TemplateName).ThenBy(t => t.TemplateId).Select(t => new RubricRow(t.TemplateId, t.TemplateName, t.ModuleType, t.EvaluatorType, t.IsActive, t.RubricCriteria.Count, t.Evaluations.Any())).ToListAsync();
        var existing = await Slot(subject, actor.UserId).AsNoTracking().OrderBy(e => e.EvaluationId).Select(e => new { e.EvaluationId, e.EvaluatorUserId }).FirstOrDefaultAsync();
        return new(subject, templates, existing is not null, existing?.EvaluatorUserId == actor.UserId ? existing.EvaluationId : null);
    }
    public async Task<EvaluationContext> ContextAsync(int templateId, string target, int id, int? studentId, GradingActor actor)
    {
        var template = await GradingRules.TemplateAsync(db, templateId);
        var subject = await SubjectAsync(target, id, studentId, actor,template.EvaluatorType);
        GradingRules.Require(template.IsActive, "Mẫu đánh giá đã tắt. Vui lòng chọn mẫu đang sử dụng.");
        GradingRules.Require(template.ModuleType == subject.Module && template.EvaluatorType == subject.EvaluatorType && GradingRules.Pair(template.ModuleType, template.EvaluatorType),
            "Mẫu đánh giá không phù hợp đối tượng hoặc vai trò được phân công.");
        var criteria = GradingRules.Rows(template); GradingRules.ValidateCriteria(criteria);
        var rubricVersion = await GradingRules.VersionAsync(db, template);
        var rubric = await new RubricService(db,clock).DetailsAsyncForEvaluation(template);
        var latest=await Slot(subject,actor.UserId).MaxAsync(e=>(int?)e.EvaluationId);
        string? appraisalStamp=null;
        if(db.Stage3Enabled&&subject.Module=="Internship"&&progress!=null){var student=await db.InternshipPlacements.Where(p=>p.PlacementId==id).Select(p=>p.StudentId).SingleAsync();appraisalStamp=(await progress.DetailsAsync("Internship",id,student,"Student")).Version;}
        return new(subject, rubric, ManagementSupport.Version(new { Actor = actor, Template = rubricVersion, Subject = subject.Version, target, id, studentId,Latest=latest,Appraisal=appraisalStamp }));
    }
    public async Task<EvaluationForm> FormAsync(int templateId, string target, int id, int? studentId, GradingActor actor)
    {
        var context = await ContextAsync(templateId, target, id, studentId, actor);
        GradingRules.Require(!await Slot(context.Subject, actor.UserId).AnyAsync(), "Bạn đã có phiếu đánh giá cho vai trò này. Không chấm trùng bằng mẫu khác.", 409);
        return new() { TemplateId = templateId, Target = target, TargetId = id, StudentId = studentId, Version = context.Version, Context = context,ProgressSummary=await Summary(context.Subject),
            Scores = context.Rubric.Criteria.Select(c => new EvaluationScoreForm { CriteriaId = c.Id }).ToList() };
    }
    private async Task<int> SaveCore(EvaluationForm form, GradingActor actor,string? evidence)
    {
        await GradingRules.AuthorizeAsync(db, actor, AppRoles.Lecturer, AppRoles.Employer);
        GradingRules.Validate(form); foreach (var row in form.Scores) GradingRules.Validate(row);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(db.Stage3Enabled)await ManagementSupport.LockAsync(db);
        await GradingRules.LockTemplateAsync(db, form.TemplateId);
        if (db.Database.IsSqlServer())
        {
            if (form.Target == "InternshipStudent") await db.Database.ExecuteSqlInterpolatedAsync($"SELECT PlacementId FROM dbo.InternshipPlacements WITH (UPDLOCK, HOLDLOCK) WHERE PlacementId={form.TargetId}");
            else await db.Database.ExecuteSqlInterpolatedAsync($"SELECT GroupId FROM dbo.ThesisGroups WITH (UPDLOCK, HOLDLOCK) WHERE GroupId={form.TargetId}");
        }
        var context = await ContextAsync(form.TemplateId, form.Target, form.TargetId, form.StudentId, actor);
        if(context.Subject.DefenseScheduleId.HasValue){await defenses!.RequireUnpublished(form.TargetId,form.StudentId!.Value);if(context.Subject.EvaluatorType=="DefenseCouncil")await defenses.RequireCouncilWithdrawn(form.TargetId,form.StudentId.Value);}
        GradingRules.Current(form.Version, context.Version);
        var existing=await Slot(context.Subject,actor.UserId).AsNoTracking().ToArrayAsync();
        Evaluation? previous=null;
        if(form.SupersedesEvaluationId.HasValue){
            GradingRules.Require(db.Stage3Enabled&&(form.Target=="InternshipStudent"||context.Subject.DefenseScheduleId.HasValue)&&!string.IsNullOrWhiteSpace(form.RevisionReason),"Phiên bản điều chỉnh cần đúng học phần và lý do.");
            previous=existing.SingleOrDefault(e=>e.EvaluationId==form.SupersedesEvaluationId&&e.EvaluatorUserId==actor.UserId);
            GradingRules.Require(previous!=null,"Phiếu gốc không thuộc bạn hoặc đã được thay thế.",409);
            if(form.Target=="InternshipStudent")await RequireWithdrawn(form.TargetId);
        }else GradingRules.Require(existing.Length==0,"Bạn đã có phiếu đánh giá cho vai trò này; không được chấm trùng.",409);
        var criteria = context.Rubric.Criteria;
        GradingRules.Require(form.Scores.Count == criteria.Count && form.Scores.Select(s => s.CriteriaId).Distinct().Count() == criteria.Count &&
            form.Scores.All(s => criteria.Any(c => c.Id == s.CriteriaId)), "Phải chấm đủ đúng các tiêu chí của mẫu, không thêm hoặc lặp tiêu chí.");
        foreach (var criterion in criteria)
        {
            var score = form.Scores.Single(s => s.CriteriaId == criterion.Id).Score;
            GradingRules.Require(score.HasValue && score >= 0 && score <= criterion.MaxScore && GradingRules.Precision(score.Value),
                "Điểm tiêu chí không được vượt điểm tối đa và chỉ có tối đa 2 chữ số thập phân.");
        }
        var evaluation = new Evaluation { TemplateId = form.TemplateId, EvaluatorUserId = actor.UserId, EvaluationTarget = form.Target,
            InternshipPlacementId = form.Target == "InternshipStudent" ? form.TargetId : null,
            ThesisGroupId = form.Target != "InternshipStudent" ? form.TargetId : null, StudentId = form.StudentId,
            TotalScore = GradingRules.Total(criteria, form.Scores), GeneralComment = ManagementSupport.Clean(form.GeneralComment), EvaluatedAt = clock.GetUtcNow().UtcDateTime,
            EvidenceFileUrl=evidence??previous?.EvidenceFileUrl,SupersedesEvaluationId=previous?.EvaluationId,DefenseScheduleId=context.Subject.DefenseScheduleId,ThesisEnterpriseAssignmentId=context.Subject.ThesisEnterpriseAssignmentId };
        foreach (var row in form.Scores) evaluation.EvaluationScores.Add(new EvaluationScore { TemplateId = form.TemplateId,
            CriteriaId = row.CriteriaId, Score = row.Score!.Value, Note = ManagementSupport.Clean(row.Note) });
        db.Evaluations.Add(evaluation); await db.SaveChangesAsync();
        await NotificationEvents.AdminsAsync(db, clock.GetUtcNow().UtcDateTime, "Có phiếu đánh giá mới",
            "Một phiếu đánh giá thành phần đã được lưu. Nhà trường có thể theo dõi tình trạng hoàn thành trong danh sách đánh giá.", "/Admin/Evaluations");
        GradingRules.Log(db, clock, actor, "Evaluation.Submitted", "Evaluation", evaluation.EvaluationId,
            "Đã lưu phiếu " + form.Target + "; rubric=" + form.TemplateId + "; không tổng hợp/công bố điểm cuối.");
        if(previous!=null)GradingRules.Log(db,clock,actor,context.Subject.DefenseScheduleId.HasValue?"GV07.EvaluationRevised":"GV06.EvaluationRevised","Evaluation",evaluation.EvaluationId,
            System.Text.Json.JsonSerializer.Serialize(new{Previous=previous.EvaluationId,Reason=form.RevisionReason!.Trim()}));
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return evaluation.EvaluationId;
    }
    public async Task<EvaluationDetails> DetailsAsync(int id, GradingActor actor)
    {
        await Authorize(actor);
        var header = await Visible(actor).Where(e => e.EvaluationId == id).Select(e => new {
            Row = new EvaluationHistoryRow(e.EvaluationId, e.EvaluationTarget == "InternshipStudent" ? e.InternshipPlacement!.Student.StudentNavigation.FullName :
                e.EvaluationTarget == "ThesisIndividual" ? e.Student!.StudentNavigation.FullName + " — " + e.ThesisGroup!.GroupName : e.ThesisGroup!.GroupName,
                e.InternshipPlacementId != null ? e.InternshipPlacement!.InternshipRound.RoundName : e.ThesisGroup!.ThesisRound.RoundName,
                e.Template.TemplateName, e.Template.EvaluatorType, e.EvaluationTarget, e.TotalScore, e.EvaluatedAt),
            Evaluator = e.EvaluatorUser.FullName, e.GeneralComment,DefenseScope=db.Stage3Enabled?e.DefenseScheduleId:null }).SingleOrDefaultAsync();
        GradingRules.Require(header is not null, "Không tìm thấy phiếu đánh giá trong phạm vi của bạn.", 404);
        var scores = await db.EvaluationScores.AsNoTracking().Where(s => s.EvaluationId == id).OrderBy(s => s.RubricCriterion.OrderIndex).ThenBy(s => s.CriteriaId)
            .Select(s => new EvaluationScoreRow(s.RubricCriterion.CriteriaName, s.Score, s.RubricCriterion.MaxScore, s.RubricCriterion.WeightPercent, s.Note)).ToListAsync();
        return new(header!.Row, header.Evaluator, header.GeneralComment, scores){DefenseScope=header.DefenseScope.HasValue};
    }
}
