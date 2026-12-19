using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Features.Internship.ViewModels;
using DoAnTotNghiep.Features.Evaluation.Services;
using DoAnTotNghiep.Features.Notifications.Services;
using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;
using static DoAnTotNghiep.Features.Internship.Services.InternshipSupport;

namespace DoAnTotNghiep.Features.Internship.Services;

public sealed partial class SelfFoundInternshipService(DoAnDbContext db, InternshipPolicy policy,
    TimeProvider clock, PrivateInternshipFiles files, InternshipPreferenceStore preferences,
    InternshipPreferenceDeployment preferenceDeployment, InternshipAllocationStore allocations,
    ExecutionProgressService progress, RoundGradingPolicyService gradingPolicies)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private async Task Authorize(InternshipActor actor, params string[] roles)
    {
        Require(db.SelfFoundTrialEnabled, "Tính năng chưa được mở trên môi trường này.", 404);
        await AuthorizeAsync(db, actor, roles);
    }

    private IQueryable<CourseEnrollment> Enrollments(int student, int round) =>
        db.CourseEnrollments.Where(e => e.StudentId == student && e.InternshipRoundId == round);

    private IQueryable<SelfFoundRequest> Scoped(InternshipActor actor) => actor.Role switch
    {
        AppRoles.Student => db.SelfFoundInternshipRequests.Where(r => r.StudentId == actor.UserId),
        AppRoles.Lecturer => db.SelfFoundInternshipRequests.Where(r => r.Status == "Approved" &&
            db.InternshipPlacements.Any(p => p.PlacementId == r.PlacementId && p.SupervisorLecturerId == actor.UserId)),
        _ => db.SelfFoundInternshipRequests
    };

    private async Task<SelfFoundRequest> Find(int id, InternshipActor actor) =>
        await Scoped(actor).SingleOrDefaultAsync(r => r.Id == id)
        ?? throw new InternshipRuleException("Không tìm thấy hồ sơ trong phạm vi của bạn.", 404);

    private IQueryable<SelfFoundStudent> StudentInfo(IQueryable<CourseEnrollment> query) =>
        query.Select(e => new SelfFoundStudent(e.StudentId, e.InternshipRoundId!.Value, e.Student.StudentCode,
            e.Student.StudentNavigation.FullName, e.Student.Class.ClassName, e.Student.Class.Major.MajorName,
            e.Student.Class.Major.Department.DepartmentName, e.Scope.InternshipRound!.RoundName,
            e.SupervisorLecturer == null ? null : e.SupervisorLecturer.LecturerNavigation.FullName,
            e.Scope.InternshipRound.InternshipStart, e.Scope.InternshipRound.InternshipEnd));

    public async Task<SelfFoundStudent[]> RoundsAsync(InternshipActor actor)
    {
        await Authorize(actor, AppRoles.Student);
        return await StudentInfo(db.CourseEnrollments.AsNoTracking().Where(e => e.StudentId == actor.UserId &&
            e.InternshipRoundId != null && e.RegistrationStatus == "Enrolled").OrderByDescending(e => e.InternshipRoundId)).ToArrayAsync();
    }

    public async Task<SelfFoundEditor> EditorAsync(InternshipActor actor, int? id, int? round, SelfFoundForm? form = null, bool preview = false)
    {
        await Authorize(actor, AppRoles.Student, AppRoles.Admin, AppRoles.Lecturer);
        var request = id is int existing ? await Find(existing, actor) : null;
        if (request == null) Require(actor.Role == AppRoles.Student, "Không tìm thấy hồ sơ.", 404);
        var student = request?.StudentId ?? actor.UserId;
        var roundId = request?.RoundId ?? round ?? 0;
        var context = await StudentInfo(Enrollments(student, roundId).AsNoTracking()).SingleOrDefaultAsync()
            ?? throw new InternshipRuleException("Không tìm thấy đăng ký học phần trong đợt.", 404);
        var history = request == null ? [] : await (from entry in db.SelfFoundInternshipEvents.AsNoTracking()
                                                     join user in db.Users on entry.ActorId equals user.UserId
                                                     where entry.RequestId == request.Id
                                                     orderby entry.Id descending
                                                     select new SelfFoundHistory(entry.Id, user.FullName, entry.OccurredAt, entry.Kind,
                                                         entry.Reason, entry.Snapshot != null && (entry.Kind == "Saved" || entry.Kind == "PendingApproval" ||
                                                             entry.Kind == "Approved" || entry.Kind == "NeedRevision" || entry.Kind == "Rejected"),
                                                         entry.EvidenceKey != null && entry.Kind == "AssessmentSubmitted")).ToArrayAsync();
        var input = form ?? new SelfFoundForm { RoundId = roundId, Version = request == null ? null : Convert.ToHexString(request.Version) };
        if (form == null && request != null) Copy(request, input);
        var conflicts = request?.Status is "Approved" or "Rejected" or "Withdrawn" ? [] : await Conflicts(student, roundId);
        return new(context, input, request, history, conflicts, preview ? input : null);
    }

    private static void Copy(SelfFoundDetails source, SelfFoundDetails target)
    {
        target.CompanyName = source.CompanyName?.Trim() ?? "";
        target.Address = source.Address?.Trim() ?? "";
        target.TaxCode = ManagementSupport.Clean(source.TaxCode);
        target.Website = ManagementSupport.Clean(source.Website);
        target.Industry = ManagementSupport.Clean(source.Industry);
        target.Position = source.Position?.Trim() ?? "";
        target.Division = ManagementSupport.Clean(source.Division);
        target.WorkDescription = source.WorkDescription?.Trim() ?? "";
        target.StartDate = source.StartDate;
        target.EndDate = source.EndDate;
        target.MentorName = source.MentorName?.Trim() ?? "";
        target.MentorTitle = ManagementSupport.Clean(source.MentorTitle);
        target.MentorPhone = source.MentorPhone?.Trim() ?? "";
        target.MentorEmail = ManagementSupport.Clean(source.MentorEmail);
        target.Pledged = source.Pledged;
    }

    private async Task<string[]> Conflicts(int student, int round)
    {
        var issues = new List<string>();
        if (await InternshipCapacity.Seats(db).AnyAsync(p => p.StudentId == student && p.RoundId == round))
            issues.Add("Sinh viên đã có nơi thực tập hoặc phân bổ chính thức đang chờ tiếp nhận.");
        if (await PendingApplications(student, round))
            issues.Add("Đang có hồ sơ ứng tuyển chưa kết thúc. Cần xử lý hồ sơ ứng tuyển trước khi phê duyệt nơi tự tìm.");
        if (preferenceDeployment.Check(db.Database.GetDbConnection()).Enabled &&
            await preferences.HasCurrentAsync(round, student))
            issues.Add("Sinh viên đã đăng ký nguyện vọng. Nếu nơi tự tìm được duyệt trước, các nguyện vọng được giữ lại nhưng sinh viên không còn thuộc diện phân bổ.");
        if (allocations.HasProposedPlacement(round, student))
            issues.Add("Đang có phương án phân bổ xem trước. Nếu duyệt nơi tự tìm, phương án đó cần được tạo lại trước khi chốt.");
        return issues.ToArray();
    }

    private Task<bool> PendingApplications(int student, int round) => db.InternshipApplications.AnyAsync(a =>
        a.StudentId == student && a.Position.InternshipRoundId == round &&
        (a.Status == "Pending" || a.Status == "Interview" || a.Status == "Offered" || a.Status == "Confirmed"));

    private async Task<(CourseEnrollment Enrollment, InternshipRound Round)> VerifyEnrollment(int student, int roundId, bool submitting)
    {
        var round = await db.InternshipRounds.SingleOrDefaultAsync(r => r.InternshipRoundId == roundId)
            ?? throw new InternshipRuleException("Không tìm thấy đợt thực tập.", 404);
        var enrollment = await Enrollments(student, roundId).Include(e => e.Student).ThenInclude(s => s.Class).ThenInclude(c => c.Major)
            .Include(e => e.Student).ThenInclude(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .Include(e => e.SupervisorLecturer).ThenInclude(l => l!.LecturerNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .SingleOrDefaultAsync() ?? throw new InternshipRuleException("Chưa đăng ký học phần cho đợt thực tập.", 409);
        Require(enrollment.RegistrationStatus == "Enrolled", "Đăng ký học phần đã ngừng hiệu lực.", 409);
        if (submitting)
        {
            policy.Refresh();
            var academic = policy.ForRound(roundId).Assess(enrollment.Student, round.DepartmentId);
            Require(academic.CanRegister, academic.Reason, 409);
            Require(enrollment.SupervisorLecturer is { } lecturer && lecturer.DepartmentId == round.DepartmentId &&
                lecturer.LecturerNavigation.IsActive && lecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer),
                "Cần có giảng viên hướng dẫn chính thức đang hoạt động.", 409);
            Require(Working(round, Now) && Now >= round.RegistrationStart, "Hiện tại đợt chưa nhận hồ sơ tự tìm hoặc đã kết thúc.", 409);
        }
        Require(!await InternshipCapacity.Seats(db).AnyAsync(p => p.StudentId == student && p.RoundId == roundId),
            "Đã có phân bổ hoặc nơi thực tập còn hiệu lực trong đợt này.", 409);
        return (enrollment, round);
    }

    private static void ValidateDetails(SelfFoundDetails form, InternshipRound round, bool required)
    {
        Validate(form);
        Require(string.IsNullOrWhiteSpace(form.Website) || Uri.TryCreate(form.Website, UriKind.Absolute, out var website) &&
            (website.Scheme == "https" || website.Scheme == "http") && !string.IsNullOrWhiteSpace(website.Host),
            "Website phải là địa chỉ HTTP hoặc HTTPS hợp lệ.");
        Require(string.IsNullOrWhiteSpace(form.MentorPhone) || form.MentorPhone.Count(char.IsAsciiDigit) is >= 8 and <= 15 &&
            form.MentorPhone.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '-' or '(' or ')' or '.'),
            "Số điện thoại người hướng dẫn không hợp lệ.");
        Require((form.StartDate == null || form.StartDate >= round.InternshipStart && form.StartDate <= round.InternshipEnd) &&
            (form.EndDate == null || form.EndDate >= round.InternshipStart && form.EndDate <= round.InternshipEnd) &&
            !(form.StartDate > form.EndDate), "Ngày thực tập phải theo thứ tự và nằm trong lịch của đợt.");
        if (!required) return;
        Require(new[] { form.CompanyName, form.Address, form.Position, form.WorkDescription, form.MentorName, form.MentorPhone }.All(x => !string.IsNullOrWhiteSpace(x)) &&
            form.StartDate.HasValue && form.EndDate.HasValue, "Cần điền doanh nghiệp, địa chỉ, vị trí, nội dung, thời gian và người hướng dẫn tại doanh nghiệp.");
        Require(form.Pledged, "Cần xác nhận cam kết trước khi gửi duyệt.");
    }

    private async Task<int> Write(InternshipActor actor, string role, Func<Task<int>> action)
    {
        await Authorize(actor, role);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await InternshipCapacity.LockAsync(db);
            await Authorize(actor, role);
            var result = await action();
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private SelfFoundEvent AddEvent(SelfFoundRequest request, InternshipActor actor, string kind, string? reason = null, bool snapshot = false,
        string? evidence = null, int? evaluation = null)
    {
        var entry = new SelfFoundEvent
        {
            RequestId = request.Id, ActorId = actor.UserId, Kind = kind, Reason = reason, OccurredAt = Now,
            Snapshot = snapshot ? JsonSerializer.Serialize(request) : null, EvidenceKey = evidence, EvaluationId = evaluation
        };
        db.SelfFoundInternshipEvents.Add(entry);
        ManagementSupport.Log(db, actor.UserId, "Internship.SelfFound." + kind, "SelfFoundInternshipRequest", request.Id);
        return entry;
    }

    private static void Match(SelfFoundRequest request, string? version) => Current(Convert.ToHexString(request.Version), version);

    public Task<int> SaveAsync(InternshipActor actor, int? id, SelfFoundForm form, bool submit) => Write(actor, AppRoles.Student, async () =>
    {
        var request = id is int existing ? await Find(existing, actor) : new SelfFoundRequest { StudentId = actor.UserId, RoundId = form.RoundId };
        Require(request.Status is "Draft" or "NeedRevision", "Hồ sơ hiện không thể chỉnh sửa.", 409);
        if (id.HasValue) Match(request, form.Version);
        else Require(!await db.SelfFoundInternshipRequests.AnyAsync(r => r.StudentId == actor.UserId && r.RoundId == form.RoundId && r.ClosedAt == null),
            "Đã có hồ sơ trong đợt này. Hãy mở hồ sơ hiện có.", 409);
        var (_, round) = await VerifyEnrollment(actor.UserId, request.RoundId, submit);
        Copy(form, request);
        ValidateDetails(request, round, submit);
        Require(!submit || form.Acceptance != null || request.AcceptanceKey != null, "Cần tải lên giấy xác nhận tiếp nhận trước khi gửi.");
        if (form.Acceptance != null) request.AcceptanceKey = await files.SaveAsync(form.Acceptance, "self-found", 5 * 1024 * 1024);
        if (form.Plan != null) request.PlanKey = await files.SaveAsync(form.Plan, "self-found", 5 * 1024 * 1024);
        if (form.Extra != null) request.ExtraKey = await files.SaveAsync(form.Extra, "self-found", 5 * 1024 * 1024);
        if (id == null) db.SelfFoundInternshipRequests.Add(request);
        if (submit)
        {
            request.Status = "PendingApproval";
            request.SubmittedAt = Now;
        }
        await db.SaveChangesAsync();
        AddEvent(request, actor, submit ? "PendingApproval" : "Saved", snapshot: true);
        if (submit)
        {
            var users = new NotificationRecipientResolver(db);
            NotificationWriter.Add(db, Now, await users.RoleAsync(AppRoles.Admin), "Hồ sơ tự tìm cần xét duyệt",
                "Sinh viên đã gửi hồ sơ hoặc bổ sung minh chứng. Vui lòng xem hồ sơ.", $"/Admin/SelfFoundInternships/{request.Id}");
            await NotifyStudent(request, "Đã gửi hồ sơ thực tập tự tìm", "Nhà trường đã nhận hồ sơ và sẽ phản hồi tại trang chi tiết.");
        }
        return request.Id;
    });

    public Task<int> WithdrawAsync(InternshipActor actor, int id, string? version) => Write(actor, AppRoles.Student, async () =>
    {
        var request = await Find(id, actor);
        Match(request, version);
        Require(request.Status is "Draft" or "PendingApproval" or "NeedRevision", "Hồ sơ đã kết thúc xử lý.", 409);
        request.Status = "Withdrawn";
        request.ClosedAt = Now;
        AddEvent(request, actor, request.Status);
        return request.Id;
    });

    public Task<int> DecideAsync(InternshipActor actor, int id, string? version, string decision, string? reason, bool confirmed) =>
        Write(actor, AppRoles.Admin, async () =>
        {
            var request = await Find(id, actor);
            Match(request, version);
            Require(request.Status == "PendingApproval", "Chỉ xử lý hồ sơ đang chờ xét duyệt.", 409);
            reason = ManagementSupport.Clean(reason);
            Require(decision is "Approved" or "NeedRevision" or "Rejected", "Quyết định không hợp lệ.");
            Require((reason?.Length ?? 0) <= 1000 && (decision == "Approved" ? confirmed : reason is { Length: >= 3 }),
                "Xác nhận phê duyệt hoặc nhập lý do từ 3 đến 1.000 ký tự.");
            if (decision == "Approved")
            {
                var (enrollment, round) = await VerifyEnrollment(request.StudentId, request.RoundId, true);
                ValidateDetails(request, round, true);
                Require(request.AcceptanceKey != null, "Thiếu giấy xác nhận tiếp nhận.");
                await using var acceptance = files.Open(request.AcceptanceKey!);
                Require(acceptance != null, "Giấy xác nhận tiếp nhận không còn trên kho.", 409);
                Require(!await PendingApplications(request.StudentId, request.RoundId), "Còn hồ sơ ứng tuyển cần xử lý trước khi phê duyệt.", 409);
                var placement = new InternshipPlacement
                {
                    StudentId = request.StudentId, InternshipRoundId = request.RoundId, CourseEnrollmentId = enrollment.EnrollmentId,
                    SupervisorLecturerId = enrollment.SupervisorLecturerId, Status = "Active",
                    ExternalCompanyName = request.CompanyName, ExternalCompanyAddress = request.Address,
                    EnterpriseSupervisorName = request.MentorName, EnterpriseSupervisorEmail = request.MentorEmail,
                    EnterpriseSupervisorPhone = request.MentorPhone, AcceptanceLetterUrl = request.AcceptanceKey, InternshipPlanUrl = request.PlanKey
                };
                db.InternshipPlacements.Add(placement);
                await db.SaveChangesAsync();
                request.PlacementId = placement.PlacementId;
                NotificationWriter.Add(db, Now, await new NotificationRecipientResolver(db).ForRoleAsync([enrollment.SupervisorLecturerId!.Value], AppRoles.Lecturer),
                    "Sinh viên đã có nơi thực tập tự tìm", "Nhà trường đã xác nhận nơi thực tập của sinh viên được phân công.",
                    $"/Lecturer/SelfFoundInternships/{id}");
            }
            request.Status = decision;
            if (decision == "Rejected") request.ClosedAt = Now;
            AddEvent(request, actor, decision, reason, snapshot: true);
            await NotifyStudent(request, "Kết quả xét duyệt nơi thực tập tự tìm", SelfFoundText.Label(decision) + ". Xem chi tiết hồ sơ để biết bước tiếp theo.");
            return id;
        });

    private async Task NotifyStudent(SelfFoundRequest request, string title, string message) =>
        NotificationWriter.Add(db, Now, await new NotificationRecipientResolver(db).ForRoleAsync([request.StudentId], AppRoles.Student),
            title, message, $"/Student/SelfFoundInternships/{request.Id}");
}
