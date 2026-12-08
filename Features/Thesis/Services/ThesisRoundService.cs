using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Thesis.ViewModels;
using DoAnTotNghiep.Areas.Admin.Services;
using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Services;

public sealed class ThesisRoundRuleException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}
public sealed record ThesisRoundActor(int UserId, string Role);

public sealed class ThesisRoundService(DoAnDbContext db, TimeProvider clock, ThesisEligibilityPolicy eligibility)
{
    private static void Require(bool condition, string message, int status = 422, string? field = null)
    { if (!condition) throw new ThesisRoundRuleException(message, status, field); }
    private async Task AuthorizeAsync(ThesisRoundActor actor) => Require(actor.Role == AppRoles.Admin &&
        await ManagementSupport.IsAdminAsync(db, actor.UserId), "Bạn không có quyền quản lý đợt khóa luận.", 403);
    private static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ThesisRoundRuleException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.", 422, errors[0].MemberNames.FirstOrDefault());
    }
    private static string? Search(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, 150)];
    private static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(7);
    private static DateTime Utc(DateTime local) => DateTime.SpecifyKind(local, DateTimeKind.Unspecified).AddHours(-7);
    private static string Version(ThesisRound r, long revision) => ManagementSupport.Version(new
    {
        r.ThesisRoundId, r.RoundName, r.TermId, r.DepartmentId, r.MaxGroupSize, r.TopicProposalEnd,
        r.RegistrationStart, r.RegistrationEnd, r.DefenseDate, r.Status, Revision = revision
    });
    private async Task<long> RevisionAsync(int id)
    {
        var key = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return await db.AuditLogs.Where(l => l.EntityName == "ThesisRound" && l.EntityId == key).MaxAsync(l => (long?)l.LogId) ?? 0;
    }
    private static void Current(string current, string? submitted) => Require(!string.IsNullOrEmpty(submitted) && current == submitted,
        "Đợt đã thay đổi hoặc biểu mẫu đã cũ. Hãy tải lại trang trước khi lưu.", 409);

    public async Task<ThesisRoundPage> ListAsync(ThesisRoundActor actor, string? search, string? status, int page)
    {
        await AuthorizeAsync(actor);
        search = Search(search); status = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        Require(status is null || ThesisRoundText.Statuses.Contains(status), "Trạng thái lọc không hợp lệ.", 400);
        var query = db.ThesisRounds.AsNoTracking().AsQueryable();
        if (search is not null) query = query.Where(r => r.RoundName.Contains(search) || r.Department.DepartmentName.Contains(search) || r.Term.TermName.Contains(search));
        if (status is not null) query = query.Where(r => r.Status == status);
        var total = await query.CountAsync();
        var pages = Math.Max(1, total == 0 ? 1 : (total - 1) / 20 + 1); page = Math.Clamp(page, 1, pages);
        var rows = await query.OrderByDescending(r => r.ThesisRoundId).Skip((page - 1) * 20).Take(20)
            .Select(r => new { Round = r, Department = r.Department.DepartmentName, Term = r.Term.TermName }).ToListAsync();
        var ids = rows.Select(r => r.Round.ThesisRoundId.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var roundIds = rows.Select(r => r.Round.ThesisRoundId).ToArray();
        var readyTopicRounds = await RoundReadinessService.ApprovedTopics(db).Where(t => roundIds.Contains(t.ThesisRoundId))
            .Select(t => t.ThesisRoundId).Distinct().ToArrayAsync();
        var acceptedRounds=db.Stage3Enabled?await db.CourseEnrollments.Where(e=>e.ThesisRoundId!=null&&roundIds.Contains(e.ThesisRoundId.Value)&&e.RegistrationStatus=="Enrolled"&&e.Scope.ThesisRoundId==e.ThesisRoundId).Select(e=>e.ThesisRoundId!.Value).Distinct().ToArrayAsync():[];
        var now = clock.GetUtcNow().UtcDateTime;
        var revisions = ids.Length == 0 ? new Dictionary<string, long>() : await db.AuditLogs
            .Where(l => l.EntityName == "ThesisRound" && ids.Contains(l.EntityId!)).GroupBy(l => l.EntityId!)
            .Select(g => new { Id = g.Key, Revision = g.Max(l => l.LogId) }).ToDictionaryAsync(x => x.Id, x => x.Revision);
        return new(rows.Select(x => { var canOpen = x.Round.Status == "Draft" && x.Round.DefenseDate != null && now >= x.Round.RegistrationStart && now < x.Round.RegistrationEnd &&
                eligibility.ForRound(x.Round.ThesisRoundId).Configured && (readyTopicRounds.Contains(x.Round.ThesisRoundId)||acceptedRounds.Contains(x.Round.ThesisRoundId));
            return new ThesisRoundRow(x.Round.ThesisRoundId, x.Round.RoundName, x.Department, x.Term,
            x.Round.MaxGroupSize, x.Round.TopicProposalEnd, x.Round.RegistrationStart, x.Round.RegistrationEnd,
            x.Round.DefenseDate, x.Round.Status, Version(x.Round, revisions.GetValueOrDefault(x.Round.ThesisRoundId.ToString(System.Globalization.CultureInfo.InvariantCulture))),
            canOpen) { Transition = ThesisRoundTransition.Preview(x.Round.Status, canOpen, x.Round.RegistrationEnd, x.Round.DefenseDate, now) };
        }).ToArray(), total, page, search, status);
    }

    public async Task PopulateAsync(ThesisRoundForm form, ThesisRoundActor actor)
    {
        await AuthorizeAsync(actor);
        form.Terms = await db.AcademicTerms.AsNoTracking().OrderByDescending(t => t.AcademicYear).ThenBy(t => t.Semester).ThenBy(t => t.TermId)
            .Select(t => new ThesisRoundChoice(t.TermId, t.TermName)).ToListAsync();
        form.Departments = await db.Departments.AsNoTracking().OrderBy(d => d.DepartmentName).ThenBy(d => d.DepartmentId)
            .Select(d => new ThesisRoundChoice(d.DepartmentId, d.DepartmentName)).ToListAsync();
    }

    public async Task<ThesisRoundForm> EditAsync(int id, ThesisRoundActor actor)
    {
        await AuthorizeAsync(actor);
        var r = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(r is not null, "Không tìm thấy đợt khóa luận.", 404);
        Require(r!.Status == "Draft", "Chỉ được sửa thông tin khi đợt còn là Bản nháp.", 409);
        var form = new ThesisRoundForm { Id = id, Name = r.RoundName, TermId = r.TermId, DepartmentId = r.DepartmentId,
            MaxGroupSize = r.MaxGroupSize, TopicProposalEnd = Local(r.TopicProposalEnd), RegistrationStart = Local(r.RegistrationStart),
            RegistrationEnd = Local(r.RegistrationEnd), DefenseDate = r.DefenseDate, Version = Version(r, await RevisionAsync(id)) };
        await PopulateAsync(form, actor); return form;
    }

    private static void Schedule(DateTime proposal, DateTime start, DateTime end, DateOnly? defense)
    {
        Require(proposal >= DateTime.MinValue.AddHours(7) && start >= DateTime.MinValue.AddHours(7) && end >= DateTime.MinValue.AddHours(7),
            "Nhập ngày giờ hợp lệ theo giờ Việt Nam.", field: nameof(ThesisRoundForm.TopicProposalEnd));
        Require(proposal <= start, "Hạn đề xuất đề tài không được sau thời điểm bắt đầu đăng ký.", field: nameof(ThesisRoundForm.TopicProposalEnd));
        Require(start < end, "Kết thúc đăng ký phải sau thời điểm bắt đầu đăng ký.", field: nameof(ThesisRoundForm.RegistrationEnd));
        Require(defense is null || defense > DateOnly.FromDateTime(end), "Ngày bảo vệ phải sau ngày kết thúc đăng ký.", field: nameof(ThesisRoundForm.DefenseDate));
    }

    private async Task<int> WriteAsync(ThesisRoundActor actor, Func<Task<int>> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (db.Database.IsSqlServer()) await ManagementSupport.LockAsync(db);
        await AuthorizeAsync(actor);
        var id = await change();
        await db.SaveChangesAsync(); await transaction.CommitAsync(); return id;
    }

    public Task<int> SaveAsync(int id, ThesisRoundForm form, ThesisRoundActor actor) => WriteAsync(actor, async () =>
    {
        Validate(form);
        Schedule(form.TopicProposalEnd!.Value, form.RegistrationStart!.Value, form.RegistrationEnd!.Value, form.DefenseDate);
        Require(await db.AcademicTerms.AnyAsync(t => t.TermId == form.TermId), "Học kỳ không tồn tại. Hãy chọn lại.", field: nameof(form.TermId));
        Require(await db.Departments.AnyAsync(d => d.DepartmentId == form.DepartmentId), "Khoa không tồn tại. Hãy chọn lại.", field: nameof(form.DepartmentId));
        if (id != 0 && db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={id}");
        var round = id == 0 ? new ThesisRound { Status = "Draft" } : await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(round is not null, "Không tìm thấy đợt khóa luận.", 404);
        if (id != 0)
        {
            Current(Version(round!, await RevisionAsync(id)), form.Version);
            Require(round!.Status == "Draft", "Chỉ được sửa thông tin khi đợt còn là Bản nháp.", 409);
            Require(round.DepartmentId == form.DepartmentId || !await db.ThesisTopics.AnyAsync(t => t.ThesisRoundId == id),
                "Đợt đã có đề tài, không được chuyển sang khoa khác.", field: nameof(form.DepartmentId));
            Require(!await db.ThesisTopics.AnyAsync(t => t.ThesisRoundId == id && t.ApprovalStatus == "Approved" && t.MaxStudentsPerGroup > form.MaxGroupSize),
                "Giới hạn nhóm không được thấp hơn sĩ số của đề tài đã duyệt.", field: nameof(form.MaxGroupSize));
        }
        var name = form.Name.Trim();
        Require(!await db.ThesisRounds.AnyAsync(r => r.ThesisRoundId != id && r.TermId == form.TermId && r.DepartmentId == form.DepartmentId && r.RoundName == name),
            "Tên đợt đã tồn tại trong cùng khoa và học kỳ. Hãy tải lại danh sách hoặc dùng tên khác.", 409, nameof(form.Name));
        round!.RoundName = name; round.TermId = form.TermId; round.DepartmentId = form.DepartmentId; round.MaxGroupSize = form.MaxGroupSize;
        round.TopicProposalEnd = Utc(form.TopicProposalEnd.Value); round.RegistrationStart = Utc(form.RegistrationStart.Value);
        round.RegistrationEnd = Utc(form.RegistrationEnd.Value); round.DefenseDate = form.DefenseDate;
        if (id == 0) { db.ThesisRounds.Add(round); await db.SaveChangesAsync(); }
        Log(actor.UserId, id == 0 ? "Thesis.RoundCreated" : "Thesis.RoundUpdated", round.ThesisRoundId, "Đã lưu thông tin đợt khóa luận.");
        return round.ThesisRoundId;
    });

    public Task<int> SetStatusAsync(int id, ThesisRoundStatusForm form, ThesisRoundActor actor) => WriteAsync(actor, async () =>
    {
        Validate(form);
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={id}");
        var r = await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(r is not null, "Không tìm thấy đợt khóa luận.", 404);
        Current(Version(r!, await RevisionAsync(id)), form.Version);
        Require(ThesisRoundText.Next(r!.Status) == form.Decision, "Không được bỏ bước, mở lại hoặc lặp thao tác chuyển trạng thái.", 409);
        Schedule(Local(r.TopicProposalEnd), Local(r.RegistrationStart), Local(r.RegistrationEnd), r.DefenseDate);
        var now = clock.GetUtcNow().UtcDateTime; var today = DateOnly.FromDateTime(Local(now));
        if (form.Decision == "Open")
        {
            Require(eligibility.ForRound(id).Configured, eligibility.ForRound(id).Label);
            Require(await RoundReadinessService.AcceptedThesisCourseAsync(db,id)||await RoundReadinessService.ApprovedTopicAsync(db, id), "Cần tiếp nhận học phần chính thức cho luồng phân công trước đề tài, hoặc có đề tài đã duyệt theo luồng hiện có.");
            Require(r.DefenseDate is not null, "Cần có ngày bảo vệ trước khi mở đợt. Hãy bổ sung trong bản nháp.");
            Require(now >= r.RegistrationStart, "Chưa đến thời điểm bắt đầu đăng ký, không thể mở đợt.");
            Require(now < r.RegistrationEnd, "Không thể mở đợt đã hết hạn đăng ký.");
        }
        if (form.Decision == "InProgress")
        {
            Require(now > r.RegistrationEnd, "Chỉ chuyển sang thực hiện sau khi hết thời gian đăng ký.");
            try { await ThesisGroupRules.ReadyRoundAsync(db, r); }
            catch (ThesisGroupRuleException error) { throw new ThesisRoundRuleException(error.Message, error.Status); }
            var assigned = await db.ThesisGroups.Where(g => g.ThesisRoundId == id && g.Status == "Registered" && g.SupervisorLecturerId != null &&
                g.ThesisRegistrations.Any(registration => registration.Status == "Approved")).ToListAsync();
            foreach (var group in assigned) group.Status = "InProgress";
        }
        if (form.Decision is "Defense" or "Closed") Require(r.DefenseDate is not null && today >= r.DefenseDate, "Chưa đến ngày bảo vệ của đợt.");
        var before = r.Status; r.Status = form.Decision;
        if(form.Decision=="Open") await NotificationEvents.ThesisOpenedAsync(db,r,now);
        Log(actor.UserId, "Thesis.RoundStatus", id, before + " -> " + form.Decision);
        return id;
    });

    public async Task<ThesisRoundScheduleForm> ScheduleFormAsync(int id, ThesisRoundActor actor)
    {
        await AuthorizeAsync(actor);
        var r = await db.ThesisRounds.AsNoTracking().SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(r is not null, "Không tìm thấy đợt khóa luận.", 404);
        Require(r!.Status != "Closed", "Đợt đã đóng, không được điều chỉnh lịch.", 409);
        return new() { Version = Version(r, await RevisionAsync(id)), TopicProposalEnd = Local(r.TopicProposalEnd),
            RegistrationStart = Local(r.RegistrationStart), RegistrationEnd = Local(r.RegistrationEnd), DefenseDate = r.DefenseDate,
            Current = Snapshot(r) };
    }

    public Task<int> AdjustScheduleAsync(int id, ThesisRoundScheduleForm form, ThesisRoundActor actor) => WriteAsync(actor, async () =>
    {
        Validate(form);
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={id}");
        var r = await db.ThesisRounds.SingleOrDefaultAsync(r => r.ThesisRoundId == id);
        Require(r is not null, "Không tìm thấy đợt khóa luận.", 404);
        Current(Version(r!, await RevisionAsync(id)), form.Version);
        Require(r!.Status != "Closed", "Đợt đã đóng, không được điều chỉnh lịch.", 409);
        Schedule(form.TopicProposalEnd!.Value, form.RegistrationStart!.Value, form.RegistrationEnd!.Value, form.DefenseDate);
        Require(r.Status == "Draft" || form.DefenseDate is not null, "Đợt đã mở phải giữ ngày bảo vệ hợp lệ.", field: nameof(form.DefenseDate));
        var proposal = Utc(form.TopicProposalEnd.Value); var start = Utc(form.RegistrationStart.Value); var end = Utc(form.RegistrationEnd.Value);
        Require(r.TopicProposalEnd != proposal || r.RegistrationStart != start || r.RegistrationEnd != end || r.DefenseDate != form.DefenseDate,
            "Lịch mới chưa có thay đổi so với lịch hiện tại.");
        var before = Snapshot(r);
        r.TopicProposalEnd = proposal; r.RegistrationStart = start; r.RegistrationEnd = end; r.DefenseDate = form.DefenseDate;
        Log(actor.UserId, "Thesis.RoundScheduleAdjusted", id, JsonSerializer.Serialize(new {
            Reason = form.Reason.Trim(), TimeZone = "UTC+7", Before = before, After = Snapshot(r)
        }));
        return id;
    });

    private static ThesisRoundScheduleSnapshot Snapshot(ThesisRound r) => new(r.ThesisRoundId, r.RoundName, r.Status,
        Local(r.TopicProposalEnd), Local(r.RegistrationStart), Local(r.RegistrationEnd), r.DefenseDate);

    private void Log(int actor, string action, int id, string detail) => db.AuditLogs.Add(new AuditLog
    {
        ActorUserId = actor, ActionType = action, EntityName = "ThesisRound", EntityId = id.ToString(System.Globalization.CultureInfo.InvariantCulture),
        DetailDescription = detail, CreatedAt = clock.GetUtcNow().UtcDateTime
    });
}
