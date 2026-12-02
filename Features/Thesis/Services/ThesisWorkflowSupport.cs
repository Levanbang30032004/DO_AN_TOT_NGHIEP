using DoAnTotNghiep.Features.Shared.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed record ThesisActor(int UserId, string Role);
public sealed class ThesisWorkflowException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}
internal static class ThesisWorkflowSupport
{
    public static async Task<bool> InitialSupervisorAsync(DoAnDbContext db, ThesisGroup group)
    {
        if(!db.Stage3Enabled || group.SupervisorLecturerId is null || group.ReviewerLecturerId is not null ||
            group.ThesisRegistrations.Any(r=>r.Status=="Approved"))return false;
        var members=group.ThesisGroupMembers.Where(m=>m.MemberStatus=="Active").Select(m=>m.StudentId).ToArray();
        return members.Length>0 && await db.CourseEnrollments.CountAsync(e=>e.ThesisRoundId==group.ThesisRoundId &&
            members.Contains(e.StudentId) && e.RegistrationStatus=="Enrolled" && e.SupervisorLecturerId==group.SupervisorLecturerId)==members.Length;
    }
    public static void Require(bool condition, string message, int status = 422, string? field = null)
    { if (!condition) throw new ThesisWorkflowException(message, status, field); }
    public static void Validate(object form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new ValidationContext(form), errors, true))
            throw new ThesisWorkflowException(errors[0].ErrorMessage ?? "Thông tin chưa hợp lệ.", field: errors[0].MemberNames.FirstOrDefault());
    }
    public static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
    public static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(7);
    public static DateTime Utc(DateTime local)
    {
        Require(local >= DateTime.MinValue.AddHours(7), "Nhập ngày giờ Việt Nam hợp lệ.");
        return DateTime.SpecifyKind(local, DateTimeKind.Unspecified).AddHours(-7);
    }
    public static async Task AuthorizeAsync(DoAnDbContext db, ThesisActor actor, params string[] roles) => Require(roles.Contains(actor.Role) &&
        await db.Users.AnyAsync(u => u.UserId == actor.UserId && u.IsActive && u.UserRoles.Any(r => r.Role.RoleCode == actor.Role) &&
            (actor.Role != AppRoles.Student || u.Student != null) && (actor.Role != AppRoles.Lecturer || u.Lecturer != null)),
        "Bạn không có quyền thực hiện thao tác này.", 403);
    public static IQueryable<ThesisGroup> Scoped(DoAnDbContext db, ThesisActor actor) => db.ThesisGroups.Where(g => actor.Role == AppRoles.Admin ||
        actor.Role == AppRoles.Student && g.ThesisGroupMembers.Any(m => m.StudentId == actor.UserId && m.MemberStatus == "Active" &&
            m.Student.Class.Major.DepartmentId == g.ThesisRound.DepartmentId) ||
        actor.Role == AppRoles.Lecturer && (g.SupervisorLecturerId == actor.UserId && g.SupervisorLecturer!.DepartmentId == g.ThesisRound.DepartmentId ||
            g.ReviewerLecturerId == actor.UserId && g.ReviewerLecturer!.DepartmentId == g.ThesisRound.DepartmentId));
    public static async Task<ThesisGroup> GroupAsync(DoAnDbContext db, int id, ThesisActor actor)
    {
        await AuthorizeAsync(db, actor, AppRoles.Admin, AppRoles.Student, AppRoles.Lecturer);
        var permitted = await Scoped(db, actor).AnyAsync(g => g.GroupId == id);
        Require(permitted, "Không tìm thấy nhóm trong phạm vi được phép.", 404);
        return await ThesisGroupRules.Query(db).Include(g => g.ThesisRegistrations).ThenInclude(r => r.ThesisTopic)
            .Include(g => g.SupervisorLecturer).ThenInclude(l => l!.LecturerNavigation)
            .Include(g => g.ReviewerLecturer).ThenInclude(l => l!.LecturerNavigation).SingleAsync(g => g.GroupId == id);
    }
    public static void Representative(ThesisGroup group, ThesisActor actor)
    {
        Require(actor.Role == AppRoles.Student && group.ThesisGroupMembers.Any(m => m.StudentId == actor.UserId &&
            m.MemberStatus == "Active" && m.MemberRole == "Leader"), "Chỉ đại diện đang hoạt động của nhóm được gửi thông tin.", 403);
        try { ThesisGroupRules.Ready(group); }
        catch (ThesisGroupRuleException error) { throw new ThesisWorkflowException(error.Message, error.Status); }
    }
    public static async Task<long> RevisionAsync(DoAnDbContext db, string entity, int id) =>
        await db.AuditLogs.Where(l => l.EntityName == entity && l.EntityId == Id(id)).MaxAsync(l => (long?)l.LogId) ?? 0;
    public static async Task<string> GroupVersionAsync(DoAnDbContext db, ThesisGroup g) => ManagementSupport.Version(new {
        g.GroupId, g.GroupName, g.GroupType, g.Status, g.SupervisorLecturerId, g.ReviewerLecturerId,
        RoundStatus = g.ThesisRound.Status, g.ThesisRound.DepartmentId, g.ThesisRound.RegistrationStart, g.ThesisRound.RegistrationEnd, g.ThesisRound.MaxGroupSize,
        Members = g.ThesisGroupMembers.OrderBy(m => m.GroupMemberId).Select(m => new { m.StudentId, m.MemberStatus, m.MemberRole,
            m.Student.Gpa, m.Student.AccumulatedCredits, m.Student.Class.Major.DepartmentId, Active = ThesisGroupRules.ActiveAccount(m) }).ToArray(),
        Wishes = g.ThesisRegistrations.OrderBy(r => r.PriorityOrder).Select(r => new { r.RegistrationId, r.TopicId, r.PriorityOrder, r.Status, r.RegisteredAt, r.ApprovedAt }).ToArray(),
        Revision = await RevisionAsync(db, "ThesisGroup", g.GroupId)
    });
    public static void Current(string actual, string? posted) => Require(!string.IsNullOrEmpty(posted) && actual == posted,
        "Dữ liệu đã thay đổi. Hãy tải lại trang và đối chiếu trước khi lưu.", 409);
    public static async Task<T> WriteAsync<T>(DoAnDbContext db, int roundId, ThesisActor actor, string[] roles, Func<Task<T>> change, bool quotaLock = false)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (db.Database.IsSqlServer())
            {
                if (quotaLock) await ManagementSupport.LockAsync(db);
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT ThesisRoundId FROM dbo.ThesisRounds WITH (UPDLOCK, HOLDLOCK) WHERE ThesisRoundId={roundId}");
            }
            await AuthorizeAsync(db, actor, roles);
            var value = await change(); await db.SaveChangesAsync(); await tx.CommitAsync(); return value;
        }
        catch { db.ChangeTracker.Clear(); throw; }
    }
    public static Task<int> RoundIdAsync(DoAnDbContext db, int groupId) => db.ThesisGroups.AsNoTracking().Where(g => g.GroupId == groupId)
        .Select(g => g.ThesisRoundId).SingleOrDefaultAsync();
    public static void Log(DoAnDbContext db, TimeProvider clock, ThesisActor actor, string action, string entity, int id, string? detail = null) =>
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor.UserId, ActionType = action, EntityName = entity, EntityId = Id(id), DetailDescription = detail, CreatedAt = clock.GetUtcNow().UtcDateTime });
}
