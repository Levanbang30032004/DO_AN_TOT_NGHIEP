using System.Text.Json;
using ClosedXML.Excel;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Internship.Services.InternshipSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class SelfFoundInternshipService
{
    private sealed record AssessmentSource(int TemplateId, string TemplateVersion);
    internal sealed record DiaryVerification(int DiaryId, string DiaryVersion);

    public Task<int> VerifyDiaryAsync(InternshipActor actor, int id, int diaryId, string? version, string? reason) =>
        Write(actor, AppRoles.Lecturer, async () =>
        {
            var request = await Approved(id, actor);
            var diary = await db.InternshipDiaries.AsNoTracking().Where(d => d.DiaryId == diaryId && d.PlacementId == request.PlacementId)
                .Include(d => d.Placement).ThenInclude(p => p.InternshipRound).SingleOrDefaultAsync();
            Require(diary != null, "Không tìm thấy nhật ký của sinh viên này.", 404);
            var actual = Version(diary!);
            Current(actual, version);
            reason = ManagementSupport.Clean(reason);
            Require(reason is { Length: >= 3 and <= 1000 }, "Ghi rõ căn cứ xác nhận từ doanh nghiệp.");
            Require(diary!.Placement.Status == "Active" && diary.Placement.InternshipRound.Status is "Open" or "InProgress" &&
                !diary.LecturerRevisionRequired && !diary.EnterpriseRevisionRequired && diary.EvidenceFileUrl != null,
                "Cần nhật ký hiện hành có minh chứng xác nhận của doanh nghiệp và không chờ chỉnh sửa.", 409);
            await using var evidence = files.Open(diary.EvidenceFileUrl!);
            Require(evidence != null, "Không tìm thấy tệp minh chứng của nhật ký.", 409);
            var snapshot = JsonSerializer.Serialize(new DiaryVerification(diaryId, actual));
            Require(!await db.SelfFoundInternshipEvents.AnyAsync(e => e.RequestId == id && e.Kind == "DiaryVerified" && e.Snapshot == snapshot),
                "Phiên bản nhật ký này đã được đối chiếu.", 409);
            AddEvent(request, actor, "DiaryVerified", reason).Snapshot = snapshot;
            await NotifyStudent(request, "GVHD đã đối chiếu nhật ký", "Nhật ký có minh chứng ngoài hệ thống đã được GVHD đối chiếu.");
            return diary.PlacementId;
        });

    private async Task<SelfFoundRequest> Approved(int id, InternshipActor actor)
    {
        var request = await Find(id, actor);
        Require(request.Status == "Approved" && request.PlacementId.HasValue &&
            await db.InternshipPlacements.AnyAsync(p => p.PlacementId == request.PlacementId &&
                p.StudentId == request.StudentId && p.InternshipRoundId == request.RoundId && p.CompanyId == null &&
                (p.Status == "Active" || p.Status == "Completed")), "Chỉ áp dụng cho nơi tự tìm đã được xác nhận.", 409);
        return request;
    }

    private IQueryable<RubricTemplate> EnterpriseTemplates() =>
        db.RubricTemplates.AsNoTracking().Where(t => t.ModuleType == "Internship" && t.EvaluatorType == "Enterprise" && t.IsActive);

    private async Task<RubricTemplate> Template(int id) =>
        await EnterpriseTemplates().Include(t => t.RubricCriteria).SingleOrDefaultAsync(t => t.TemplateId == id)
        ?? throw new InternshipRuleException("Mẫu phiếu doanh nghiệp không còn hiệu lực.", 409);

    private Task<SelfFoundEvent?> LatestAssessment(int id) => db.SelfFoundInternshipEvents.AsNoTracking().Where(e => e.RequestId == id &&
        (e.Kind == "AssessmentSubmitted" || e.Kind == "AssessmentReturned" || e.Kind == "AssessmentRecorded"))
        .OrderByDescending(e => e.Id).FirstOrDefaultAsync();

    private static AssessmentSource Source(SelfFoundEvent entry) =>
        JsonSerializer.Deserialize<AssessmentSource>(entry.Snapshot ?? "") ?? throw new InternshipRuleException("Thiếu nguồn mẫu của phiếu.", 409);

    public async Task<SelfFoundAssessment> AssessmentAsync(InternshipActor actor, int id, SelfFoundAssessmentForm? form = null)
    {
        await Authorize(actor, AppRoles.Admin, AppRoles.Student);
        var request = await Approved(id, actor);
        var student = await StudentInfo(Enrollments(request.StudentId, request.RoundId).AsNoTracking()).SingleAsync();
        var latest = await LatestAssessment(id);
        var templates = await EnterpriseTemplates().OrderBy(t => t.TemplateName).Select(t => new InternshipChoice(t.TemplateId, t.TemplateName)).ToArrayAsync();
        var template = latest?.Kind == "AssessmentSubmitted" ? await db.RubricTemplates.AsNoTracking()
            .Include(t => t.RubricCriteria).SingleOrDefaultAsync(t => t.TemplateId == Source(latest).TemplateId) : null;
        if (latest?.Kind == "AssessmentRecorded")
        {
            var evaluation = await db.Evaluations.AsNoTracking().SingleAsync(e => e.EvaluationId == latest.EvaluationId);
            template = await db.RubricTemplates.AsNoTracking().Include(t => t.RubricCriteria).SingleAsync(t => t.TemplateId == evaluation.TemplateId);
            if (actor.Role == AppRoles.Admin)
            {
                var publication = await LatestPublication(request.PlacementId!.Value);
                if (publication != null && publication != "Result.Withdrawn.v1") form = null;
                else form ??= new SelfFoundAssessmentForm
                {
                    EntryId = latest.Id, PreviousId = evaluation.EvaluationId,
                    Scores = await db.EvaluationScores.Where(s => s.EvaluationId == evaluation.EvaluationId)
                        .OrderBy(s => s.RubricCriterion.OrderIndex)
                        .Select(s => new Features.Evaluation.ViewModels.EvaluationScoreForm { CriteriaId = s.CriteriaId, Score = s.Score }).ToListAsync()
                };
            }
        }
        if (actor.Role == AppRoles.Admin && latest?.Kind == "AssessmentSubmitted" && template != null)
            form ??= new SelfFoundAssessmentForm { EntryId = latest.Id,
                Scores = GradingRules.Rows(template!).Select(c => new Features.Evaluation.ViewModels.EvaluationScoreForm { CriteriaId = c.Id }).ToList() };
        return new(id, request.PlacementId!.Value, $"{student.Code} · {student.Name}", request.CompanyName, request.MentorName,
            templates, latest?.Id, latest?.Kind, latest?.Reason, template?.TemplateName, template == null ? [] : GradingRules.Rows(template), form);
    }

    public async Task<byte[]> AssessmentTemplateAsync(InternshipActor actor, int id, int templateId)
    {
        await Authorize(actor, AppRoles.Student);
        var request = await Approved(id, actor);
        var student = await StudentInfo(Enrollments(request.StudentId, request.RoundId).AsNoTracking()).SingleAsync();
        var template = await Template(templateId);
        var criteria = GradingRules.Rows(template);
        GradingRules.ValidateCriteria(criteria);
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Phiếu đánh giá thực tập");
        sheet.Cell("A1").Value = "PHIẾU ĐÁNH GIÁ CỦA ĐƠN VỊ THỰC TẬP";
        sheet.Cell("A2").Value = student.Code + " · " + student.Name;
        sheet.Cell("A3").Value = request.CompanyName;
        sheet.Cell("A4").Value = template.TemplateName;
        sheet.Cell("A5").Value = "Xác nhận nhật ký thực tập và ghi điểm từng tiêu chí. Ký, ghi rõ họ tên và ngày xác nhận.";
        string[] headers = ["Tiêu chí", "Điểm tối đa", "Trọng số (%)", "Điểm đánh giá", "Nhận xét"];
        for (var i = 0; i < headers.Length; i++) sheet.Cell(7, i + 1).Value = headers[i];
        for (var i = 0; i < criteria.Count; i++)
        {
            var criterion = criteria[i];
            sheet.Cell(i + 8, 1).Value = criterion.Name;
            sheet.Cell(i + 8, 2).Value = criterion.MaxScore;
            sheet.Cell(i + 8, 3).Value = criterion.Weight;
        }
        sheet.Cell(criteria.Count + 10, 1).Value = "Người xác nhận tại doanh nghiệp (ký, ghi rõ họ tên)";
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Row(7).Style.Font.Bold = true;
        sheet.Columns(2, 5).Width = 17;
        sheet.Column(1).Width = 46;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public Task<int> SubmitAssessmentAsync(InternshipActor actor, int id, int templateId, int? previousEventId, IFormFile? evidence) =>
        Write(actor, AppRoles.Student, async () =>
        {
            var request = await Approved(id, actor);
            var latest = await LatestAssessment(id);
            Require(latest?.Id == previousEventId && (latest == null || latest.Kind == "AssessmentReturned"),
                "Phiếu đã được gửi hoặc đang có phiên bản khác.", 409);
            Require(evidence != null, "Cần nộp phiếu đã được doanh nghiệp ký xác nhận.");
            var template = await Template(templateId);
            var source = new AssessmentSource(templateId, await GradingRules.VersionAsync(db, template));
            var key = await files.SaveAsync(evidence!, "self-found", 5 * 1024 * 1024);
            AddEvent(request, actor, "AssessmentSubmitted", evidence: key).Snapshot = JsonSerializer.Serialize(source);
            await NotificationEvents.AdminsAsync(db, Now, "Có phiếu đánh giá thực tập tự tìm",
                "Sinh viên đã nộp phiếu đánh giá của doanh nghiệp ngoài hệ thống.", $"/Admin/SelfFoundInternships/{id}/Assessment");
            await NotifyStudent(request, "Đã nhận phiếu đánh giá thực tập", "Nhà trường sẽ kiểm tra phiếu của doanh nghiệp.");
            return id;
        });

    public Task<int> ReturnAssessmentAsync(InternshipActor actor, int id, int entryId, string? reason) =>
        Write(actor, AppRoles.Admin, async () =>
        {
            var request = await Approved(id, actor);
            var latest = await LatestAssessment(id);
            Require(latest is { Kind: "AssessmentSubmitted" } && latest.Id == entryId, "Phiếu đã được xử lý hoặc phiên bản đã đổi.", 409);
            reason = ManagementSupport.Clean(reason);
            Require(reason is { Length: >= 3 and <= 1000 }, "Cần nhập lý do từ 3 đến 1.000 ký tự.");
            AddEvent(request, actor, "AssessmentReturned", reason);
            await NotifyStudent(request, "Cần nộp lại phiếu đánh giá", "Xem chi tiết hồ sơ tự tìm để đọc yêu cầu bổ sung.");
            return id;
        });

    private Task<string?> LatestPublication(int placementId) => db.AuditLogs.AsNoTracking().Where(l =>
        l.EntityName == "FinalResultPublication" && l.EntityId == "Internship:" + placementId).OrderByDescending(l => l.LogId)
        .Select(l => l.ActionType).FirstOrDefaultAsync();

    public Task<int> RecordAssessmentAsync(InternshipActor actor, int id, SelfFoundAssessmentForm form) =>
        Write(actor, AppRoles.Admin, async () =>
        {
            Validate(form);
            var request = await Approved(id, actor);
            Require(actor.UserId != request.StudentId, "Không được tự nhập điểm cho chính mình.", 403);
            var placement = request.PlacementId!.Value;
            var latest = await LatestAssessment(id);
            Require(latest?.Id == form.EntryId && latest.Kind is "AssessmentSubmitted" or "AssessmentRecorded",
                "Phiếu hoặc phiên bản đã thay đổi.", 409);
            Require(latest!.EvaluationId == form.PreviousId, "Phiếu điều chỉnh không khớp phiên bản hiện hành.", 409);
            var publication = await LatestPublication(placement);
            Require(publication == null || publication == "Result.Withdrawn.v1", "Phải thu hồi công bố điểm trước khi điều chỉnh phiếu.", 409);
            var reason = ManagementSupport.Clean(form.Note);
            Require(form.PreviousId == null || reason is { Length: >= 3 }, "Cần lưu lý do hiệu chỉnh.");
            var submitted = await db.SelfFoundInternshipEvents.AsNoTracking().Where(e => e.RequestId == id && e.Kind == "AssessmentSubmitted")
                .OrderByDescending(e => e.Id).FirstAsync();
            await using var evidence = files.Open(submitted.EvidenceKey!);
            Require(evidence != null, "Thiếu minh chứng phiếu có chữ ký.", 409);
            var source = Source(submitted);
            await GradingRules.LockTemplateAsync(db, source.TemplateId);
            var rubric = await Template(source.TemplateId);
            Require(source.TemplateVersion == await GradingRules.VersionAsync(db, rubric), "Mẫu đã đổi sau khi sinh viên nộp phiếu. Yêu cầu nộp lại theo mẫu hiện hành.", 409);
            var criteria = GradingRules.Rows(rubric);
            GradingRules.ValidateCriteria(criteria);
            var points = form.Scores ?? [];
            Require(points.Count == criteria.Count && criteria.All(c => points.Count(s => s.CriteriaId == c.Id && s.Score is decimal score &&
                score >= 0 && score <= c.MaxScore && GradingRules.Precision(score)) == 1), "Cần nhập đúng điểm cho từng tiêu chí của phiếu.");
            Require(!await db.Evaluations.AnyAsync(e => e.InternshipPlacementId == placement && e.Template.EvaluatorType == "Enterprise" &&
                e.EvaluationId != form.PreviousId && !db.Evaluations.Any(n => n.SupersedesEvaluationId == e.EvaluationId)),
                "Đã có phiếu doanh nghiệp khác cho nơi thực tập này.", 409);
            await gradingPolicies.RequireForGradingAsync(request.RoundId);
            var appraisal = await progress.DetailsAsync("Internship", placement, request.StudentId, AppRoles.Student);
            Require(appraisal.Appraised, "Cần GVHD thẩm định tiến độ trước khi nhập phiếu.", 409);
            var evaluation = new DoAnTotNghiep.Models.Entities.Evaluation
            {
                TemplateId = source.TemplateId, InternshipPlacementId = placement, EvaluatorUserId = actor.UserId,
                EvaluationTarget = "InternshipStudent", TotalScore = GradingRules.Total(criteria, points), GeneralComment = reason,
                EvaluatedAt = Now, EvidenceFileUrl = submitted.EvidenceKey, SupersedesEvaluationId = form.PreviousId,
                EvaluationScores = points.Select(s => new EvaluationScore { TemplateId = source.TemplateId, CriteriaId = s.CriteriaId, Score = s.Score!.Value }).ToList()
            };
            db.Evaluations.Add(evaluation);
            await db.SaveChangesAsync();
            AddEvent(request, actor, "AssessmentRecorded", reason, evaluation: evaluation.EvaluationId);
            await NotifyStudent(request, "Phiếu đánh giá đã được ghi nhận", "Điểm học phần sẽ hiển thị khi được nhà trường công bố.");
            return id;
        });
}
