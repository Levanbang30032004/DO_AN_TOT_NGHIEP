using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class ThesisTopicRuleException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}
public sealed record ThesisTopicActor(int UserId, string Role);

public sealed partial class ThesisTopicService(DoAnDbContext db, TimeProvider clock,ThesisAgreementService? agreementService=null)
{
    private readonly ThesisAgreementService agreement=agreementService??new(db,clock,new(new ConfigurationBuilder().Build()));
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static void Require(bool valid, string message, int status = 422, string? field = null)
    { if (!valid) throw new ThesisTopicRuleException(message, status, field); }
    private static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ThesisTopicRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.", field: errors[0].MemberNames.FirstOrDefault());
    }
    private async Task<Lecturer?> AuthorizeAsync(ThesisTopicActor actor)
    {
        Require(actor.Role is AppRoles.Admin or AppRoles.Lecturer, "Bạn không có quyền quản lý đề tài.", 403);
        Require(await db.Users.AnyAsync(u => u.UserId == actor.UserId && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == actor.Role)), "Bạn không có quyền quản lý đề tài.", 403);
        if (actor.Role == AppRoles.Admin) return null;
        var lecturer = await db.Lecturers.AsNoTracking().SingleOrDefaultAsync(l => l.LecturerId == actor.UserId);
        Require(lecturer is not null, "Không tìm thấy hồ sơ giảng viên.", 403);
        return lecturer;
    }
    private bool ProposalOpen(ThesisRound round) => round.Status == "Draft" && Now < round.TopicProposalEnd;
    private bool ReviewOpen(ThesisRound round) => round.Status is "Draft" or "Open" && Now < round.RegistrationStart;
    private static bool Editable(string status) => status is "Pending" or "Rejected" or "RevisionRequired";
    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
    private async Task<long> RevisionAsync(int id) => await db.AuditLogs.Where(l => l.EntityName == "ThesisTopic" && l.EntityId == Id(id)).MaxAsync(l => (long?)l.LogId) ?? 0;
    private static string Version(ThesisTopic topic, long revision) => ManagementSupport.Version(new {
        topic.TopicId, topic.ThesisRoundId, topic.LecturerId, topic.ProposedByStudentId, topic.Title, topic.Description,
        topic.Requirements, topic.Technologies, topic.MaxGroupCount, topic.MaxStudentsPerGroup, topic.ApprovalStatus,
        topic.DepartmentHeadNote, topic.CreatedAt, Revision = revision,
        topic.ThesisRound.DepartmentId, topic.ThesisRound.Status, topic.ThesisRound.MaxGroupSize,
        topic.ThesisRound.TopicProposalEnd, topic.ThesisRound.RegistrationStart, topic.ThesisRound.RegistrationEnd
    });
    private async Task CurrentAsync(ThesisTopic topic, string? submitted) => Require(!string.IsNullOrEmpty(submitted) &&
        submitted == Version(topic, await RevisionAsync(topic.TopicId)), "Đề tài hoặc đợt đã thay đổi. Hãy tải lại trang trước khi thao tác.", 409);
    private IQueryable<ThesisTopic> Query(ThesisTopicActor actor) => db.ThesisTopics.Where(t => t.LecturerId != null && t.ProposedByStudentId == null &&
        (actor.Role == AppRoles.Admin || t.LecturerId == actor.UserId));
    private async Task<ThesisTopic> TopicAsync(int id, ThesisTopicActor actor, bool tracking = false)
    {
        var query = Query(actor).Include(t => t.ThesisRound).ThenInclude(r => r.Department).Include(t => t.Lecturer).ThenInclude(l => l!.LecturerNavigation);
        var topic = await (tracking ? query : query.AsNoTracking()).SingleOrDefaultAsync(t => t.TopicId == id);
        Require(topic is not null, "Không tìm thấy đề tài trong phạm vi của bạn.", 404);
        return topic!;
    }
    private async Task LockRoundAsync(int id)
    {
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={id}");
    }
    private void Log(ThesisTopicActor actor, string action, ThesisTopic topic, string detail) => db.AuditLogs.Add(new AuditLog {
        ActorUserId = actor.UserId, ActionType = action, EntityName = "ThesisTopic", EntityId = Id(topic.TopicId), DetailDescription = detail, CreatedAt = Now });

    public async Task<ThesisTopicPage> ListAsync(ThesisTopicActor actor, string? search, string? status, int? roundId, int page)
    {
        var lecturer = await AuthorizeAsync(actor);
        search = ManagementSupport.Clean(search); if (search?.Length > 150) search = search[..150];
        status = ManagementSupport.Clean(status);
        Require(status is null || ThesisTopicText.Statuses.Contains(status), "Trạng thái lọc không hợp lệ.", 400);
        var query = Query(actor).AsNoTracking();
        if (search is not null) query = query.Where(t => t.Title.Contains(search) || t.ThesisRound.RoundName.Contains(search) || t.Lecturer!.LecturerNavigation.FullName.Contains(search));
        if (status is not null) query = query.Where(t => t.ApprovalStatus == status);
        if (roundId is not null) query = query.Where(t => t.ThesisRoundId == roundId);
        var total = await query.CountAsync();
        var pages = Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1); page = Math.Clamp(page, 1, pages);
        var rows = await query.OrderByDescending(t => t.TopicId).Skip((page - 1) * 20).Take(20).Select(t =>
            new ThesisTopicRow(t.TopicId, t.Title, t.ThesisRound.RoundName, t.ThesisRound.Department.DepartmentName,
                t.Lecturer!.LecturerNavigation.FullName, t.MaxGroupCount, t.MaxStudentsPerGroup, t.ApprovalStatus, t.CreatedAt)).ToListAsync();
        var departmentId = lecturer?.DepartmentId;
        var rounds = await db.ThesisRounds.AsNoTracking().Where(r => departmentId == null || r.DepartmentId == departmentId)
            .OrderByDescending(r => r.ThesisRoundId).Select(r => new ThesisTopicRoundChoice(r.ThesisRoundId, r.RoundName, r.MaxGroupSize, r.TopicProposalEnd)).ToListAsync();
        return new(rows, total, page, search, status, roundId, rounds);
    }

    public async Task PopulateAsync(ThesisTopicForm form, ThesisTopicActor actor)
    {
        var lecturer = await AuthorizeAsync(actor);
        Require(lecturer is not null, "Chỉ giảng viên được đề xuất đề tài.", 403);
        var now = Now;
        form.Rounds = await db.ThesisRounds.AsNoTracking().Where(r => r.DepartmentId == lecturer!.DepartmentId &&
            (form.Id > 0 ? r.ThesisRoundId == form.ThesisRoundId : r.Status == "Draft" && r.TopicProposalEnd > now))
            .OrderByDescending(r => r.ThesisRoundId).Select(r => new ThesisTopicRoundChoice(r.ThesisRoundId, r.RoundName, r.MaxGroupSize, r.TopicProposalEnd)).ToListAsync();
    }

    public async Task<ThesisTopicDetails> DetailsAsync(int id, ThesisTopicActor actor)
    {
        var lecturer = await AuthorizeAsync(actor);
        var topic = await TopicAsync(id, actor);
        var round = topic.ThesisRound;
        return new(topic.TopicId, topic.Title, topic.Description, topic.Requirements, topic.Technologies, topic.MaxGroupCount,
            topic.MaxStudentsPerGroup, topic.ApprovalStatus, topic.DepartmentHeadNote, topic.CreatedAt,
            topic.Lecturer!.LecturerNavigation.FullName, round.RoundName, round.Department.DepartmentName, round.Status,
            round.TopicProposalEnd, round.RegistrationStart,
            lecturer is not null && lecturer.DepartmentId == round.DepartmentId && ProposalOpen(round) && Editable(topic.ApprovalStatus),
            actor.Role == AppRoles.Admin && (ReviewOpen(round)||agreement.RecordingOpen(round)&&await agreement.LinkedRecordingAsync(topic)) && topic.ApprovalStatus == "Pending", Version(topic, await RevisionAsync(id)));
    }

    public async Task<ThesisTopicForm> EditAsync(int id, ThesisTopicActor actor)
    {
        var lecturer = await AuthorizeAsync(actor);
        Require(lecturer is not null, "Chỉ giảng viên được sửa đề xuất của mình.", 403);
        var topic = await TopicAsync(id, actor);
        Require(lecturer!.DepartmentId == topic.ThesisRound.DepartmentId && ProposalOpen(topic.ThesisRound), "Đợt không còn nhận đề xuất hoặc không thuộc khoa của bạn.");
        Require(Editable(topic.ApprovalStatus), "Đề tài đã duyệt không được sửa.", 409);
        var form = new ThesisTopicForm { Id = id, ThesisRoundId = topic.ThesisRoundId, Title = topic.Title, Description = topic.Description,
            Requirements = topic.Requirements, Technologies = topic.Technologies, MaxGroupCount = topic.MaxGroupCount,
            MaxStudentsPerGroup = topic.MaxStudentsPerGroup, Version = Version(topic, await RevisionAsync(id)) };
        await PopulateAsync(form, actor); return form;
    }

    public async Task<int> SaveAsync(int id, ThesisTopicForm form, ThesisTopicActor actor)
    {
        Validate(form);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockRoundAsync(form.ThesisRoundId);
        var lecturer = await AuthorizeAsync(actor);
        Require(lecturer is not null, "Chỉ giảng viên được đề xuất đề tài.", 403);
        var round = await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == form.ThesisRoundId);
        Require(round is not null, "Đợt khóa luận không tồn tại.", 404);
        Require(round!.DepartmentId == lecturer!.DepartmentId, "Chỉ được đề xuất trong đợt thuộc khoa của mình.", 403);
        Require(ProposalOpen(round), "Đợt phải còn là Bản nháp và chưa đến hạn kết thúc đề xuất.");
        Require(form.MaxStudentsPerGroup <= round.MaxGroupSize, "Số thành viên vượt giới hạn nhóm của đợt.", field: nameof(form.MaxStudentsPerGroup));
        var title = form.Title.Trim(); var description = form.Description.Trim();
        Require(title.Length > 0 && description.Length > 0, "Tên và mô tả đề tài không được chỉ chứa khoảng trắng.");
        ThesisTopic topic;
        if (id == 0)
        {
            topic = new ThesisTopic { ThesisRound = round, LecturerId = actor.UserId, CreatedAt = Now };
        }
        else
        {
            topic = await TopicAsync(id, actor, tracking: true);
            Require(topic.ThesisRoundId == form.ThesisRoundId, "Không được chuyển đề tài sang đợt khác.", 409);
            await CurrentAsync(topic, form.Version);
            Require(Editable(topic.ApprovalStatus), "Đề tài đã duyệt không được sửa.", 409);
            Require(!await db.ThesisRegistrations.AnyAsync(r => r.TopicId == id), "Đề tài đã có nguyện vọng đăng ký, không được sửa.", 409);
        }
        var normalized = title.ToUpperInvariant();
        Require(!await db.ThesisTopics.AnyAsync(t => t.TopicId != id && t.ThesisRoundId == form.ThesisRoundId &&
            t.LecturerId == actor.UserId && t.Title.ToUpper() == normalized), "Bạn đã có đề tài cùng tên trong đợt này.", 409, nameof(form.Title));
        var before = topic.ApprovalStatus;
        topic.Title = title; topic.Description = description; topic.Requirements = ManagementSupport.Clean(form.Requirements);
        topic.Technologies = ManagementSupport.Clean(form.Technologies); topic.MaxGroupCount = form.MaxGroupCount;
        topic.MaxStudentsPerGroup = form.MaxStudentsPerGroup; topic.ApprovalStatus = "Pending";
        if (id == 0) { db.ThesisTopics.Add(topic); await db.SaveChangesAsync(); }
        await NotificationEvents.AdminsAsync(db,Now,"Đề tài khóa luận chờ duyệt","Giảng viên đã đề xuất hoặc gửi lại đề tài cần xét duyệt trước khi mở đăng ký.","/Admin/ThesisTopics/Details/"+topic.TopicId);
        Log(actor, id == 0 ? "Thesis.TopicCreated" : "Thesis.TopicUpdated", topic, id == 0 ? "Giảng viên gửi đề xuất chờ duyệt." : before + " -> Pending; giảng viên cập nhật/gửi lại đề xuất.");
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return topic.TopicId;
    }

    public async Task ReviewAsync(int id, ThesisTopicReviewForm form, ThesisTopicActor actor)
    {
        Validate(form);
        agreement.RefreshForWrite();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        Require(actor.Role == AppRoles.Admin, "Chỉ Admin được xét duyệt đề tài.", 403);
        await AuthorizeAsync(actor);
        var roundId = await db.ThesisTopics.Where(t => t.TopicId == id).Select(t => (int?)t.ThesisRoundId).SingleOrDefaultAsync();
        Require(roundId is not null, "Không tìm thấy đề tài.", 404);
        await LockRoundAsync(roundId!.Value);
        var topic = await TopicAsync(id, actor, tracking: true);
        await CurrentAsync(topic, form.Version);
        var linked=agreement.RecordingOpen(topic.ThesisRound)&&await agreement.LinkedRecordingAsync(topic);
        Require(ReviewOpen(topic.ThesisRound)||linked, "Đã hết hạn duyệt nội dung hoặc đề tài chưa liên kết đúng nhóm và GVHD chính thức.");
        Require(topic.ApprovalStatus == "Pending", "Đề tài không còn ở trạng thái chờ duyệt.", 409);
        Require(linked||!await db.ThesisRegistrations.AnyAsync(r => r.TopicId == id), "Đề tài đã có đăng ký, không được đổi kết quả.", 409);
        if (form.Decision == "Approved")
        {
            Require(topic.Lecturer!.DepartmentId == topic.ThesisRound.DepartmentId &&
                await db.Users.AnyAsync(u => u.UserId == topic.LecturerId && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer)),
                "Giảng viên đề xuất phải còn hoạt động, có quyền Giảng viên và thuộc khoa của đợt.");
            Require(topic.MaxGroupCount >= 1 && topic.MaxStudentsPerGroup >= 1 && topic.MaxStudentsPerGroup <= topic.ThesisRound.MaxGroupSize,
                "Chỉ tiêu/sĩ số đề tài không phù hợp với đợt. Giảng viên cần điều chỉnh đề xuất.");
        }
        topic.ApprovalStatus = form.Decision; topic.DepartmentHeadNote = ManagementSupport.Clean(form.Note);
        if (topic.LecturerId is int lecturerId)
            NotificationWriter.Add(db, clock.GetUtcNow().UtcDateTime, [lecturerId], form.Decision == "Approved" ? "Đề tài đã được duyệt" : "Đề tài bị từ chối",
                "Nhà trường đã có kết quả xét duyệt đề tài của bạn. Vui lòng xem chi tiết đề tài.", $"/Lecturer/ThesisTopics/Details/{id}");
        Log(actor, "Thesis.TopicReviewed", topic, "Pending -> " + form.Decision + "; Ghi chú Admin: " + (topic.DepartmentHeadNote ?? "Không có"));
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
}
