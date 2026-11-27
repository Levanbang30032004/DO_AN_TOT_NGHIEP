using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed class ThesisGroupRuleException(string message, int status = 422, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}
internal static class ThesisGroupRules
{
    public static void Require(bool valid, string message, int status = 422, string? field = null)
    { if (!valid) throw new ThesisGroupRuleException(message, status, field); }
    public static bool ActiveAccount(ThesisGroupMember member) => member.Student.StudentNavigation.IsActive &&
        member.Student.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student);
    public static bool RegistrationOpen(ThesisRound round, DateTime now) => round.Status == "Open" &&
        now >= round.RegistrationStart && now < round.RegistrationEnd;
    public static IQueryable<ThesisGroup> Query(DoAnDbContext db) => db.ThesisGroups.Include(g => g.ThesisRound)
        .Include(g => g.ThesisGroupMembers).ThenInclude(m => m.Student).ThenInclude(s => s.Class).ThenInclude(c => c.Major)
        .Include(g => g.ThesisGroupMembers).ThenInclude(m => m.Student).ThenInclude(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role);
    public static void Ready(ThesisGroup group)
    {
        var members = group.ThesisGroupMembers.Where(m => m.MemberStatus == "Active").ToArray();
        Require(members.Length > 0 && members.Length <= group.ThesisRound.MaxGroupSize &&
            (group.GroupType == "Group" || group.GroupType == "Individual" && members.Length == 1),
            $"Nhóm #{group.GroupId} chưa có sĩ số hợp lệ.");
        Require(members.All(m => m.ThesisRoundId == group.ThesisRoundId && ActiveAccount(m) && m.Student.Class.Major.DepartmentId == group.ThesisRound.DepartmentId),
            $"Nhóm #{group.GroupId} có thành viên không còn tài khoản Student hoạt động trong khoa.");
        Require(members.Count(m => m.MemberRole == "Leader") == 1,
            $"Nhóm #{group.GroupId} phải có đúng một đại diện đang hoạt động.");
    }
    // Called while holding the same round transaction lock as membership changes.
    public static async Task ReadyRoundAsync(DoAnDbContext db, ThesisRound round)
    {
        var groups = await Query(db).AsNoTracking().Where(g => g.ThesisRoundId == round.ThesisRoundId &&
            (g.ThesisGroupMembers.Any(m => m.MemberStatus == "Active") || g.Status != "Forming" ||
             g.ThesisRegistrations.Any() || g.ThesisSubmissions.Any() || g.SupervisorLecturerId != null || g.ReviewerLecturerId != null)).ToListAsync();
        foreach (var group in groups)
        {
            Ready(group);
        }
    }
}
