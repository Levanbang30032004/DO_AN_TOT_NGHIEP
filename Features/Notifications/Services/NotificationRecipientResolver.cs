using DoAnTotNghiep.Features.Internship.Services;
using DoAnTotNghiep.Data;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Notifications.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;
using Lecturer = global::DoAnTotNghiep.Models.Entities.Lecturer;

public sealed class NotificationRecipientResolver(DoAnDbContext db, InternshipPolicy? policy = null)
{
    private IQueryable<User> Active => db.Users.AsNoTracking().Where(u => u.IsActive && u.UserRoles.Any(r =>
        r.Role.RoleCode == AppRoles.Admin || r.Role.RoleCode == AppRoles.Student && u.Student != null ||
        r.Role.RoleCode == AppRoles.Lecturer && u.Lecturer != null || r.Role.RoleCode == AppRoles.Employer &&
        u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved"));
    public Task<bool> IsActiveAsync(int userId) => Active.AnyAsync(u => u.UserId == userId);
    public async Task<int[]> RoleAsync(string role) => await Active.Where(u => role == "All" || u.UserRoles.Any(r => r.Role.RoleCode == role &&
        (role != AppRoles.Student || u.Student != null) && (role != AppRoles.Lecturer || u.Lecturer != null) &&
        (role != AppRoles.Employer || u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved")))
        .OrderBy(u => u.UserId).Select(u => u.UserId).ToArrayAsync();
    public Task<int[]> StudentsAsync(int departmentId) => Active.Where(u => u.Student != null && u.Student.Class.Major.DepartmentId == departmentId &&
        u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student)).Select(u => u.UserId).ToArrayAsync();
    public Task<int[]> LecturersAsync(int departmentId) => Active.Where(u => u.Lecturer != null && u.Lecturer.DepartmentId == departmentId &&
        u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer)).Select(u => u.UserId).ToArrayAsync();
    public Task<int[]> FilterAsync(IEnumerable<int> ids)
    {
        var candidates = ids.Distinct().ToArray(); return Active.Where(u => candidates.Contains(u.UserId)).Select(u => u.UserId).ToArrayAsync();
    }
    public Task<int[]> ForRoleAsync(IEnumerable<int> ids, string role)
    {
        var candidates = ids.Distinct().ToArray();
        return Active.Where(u => candidates.Contains(u.UserId) && u.UserRoles.Any(r => r.Role.RoleCode == role) &&
            (role != AppRoles.Employer || u.CompanyCompanyNavigation != null && u.CompanyCompanyNavigation.VerificationStatus == "Approved"))
            .Select(u => u.UserId).ToArrayAsync();
    }
    public Task<int[]> GroupStudentsAsync(int groupId) => Active.Where(u => u.Student != null && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) &&
        db.ThesisGroupMembers.Any(m => m.GroupId == groupId && m.StudentId == u.UserId && m.MemberStatus == "Active" && m.Student.Class.Major.DepartmentId == m.ThesisGroup.ThesisRound.DepartmentId))
        .Select(u => u.UserId).ToArrayAsync();
    public async Task<int[]> GroupLecturersAsync(int groupId)
    {
        var group = await db.ThesisGroups.AsNoTracking().Where(g => g.GroupId == groupId).Select(g => new { g.SupervisorLecturerId, g.ReviewerLecturerId, g.ThesisRound.DepartmentId }).SingleAsync();
        return await Active.Where(u => u.Lecturer != null && u.Lecturer.DepartmentId == group.DepartmentId &&
            (u.UserId == group.SupervisorLecturerId || u.UserId == group.ReviewerLecturerId) && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Lecturer)).Select(u => u.UserId).ToArrayAsync();
    }
    public async Task<int[]> EligibleInternshipStudentsAsync(int roundId, int? positionId, DateTime now)
    {
        var round = await db.InternshipRounds.AsNoTracking().SingleAsync(r => r.InternshipRoundId == roundId);
        var eligibility = policy?.ForRound(roundId) ?? new InternshipEligibility(null, null);
        return await EligibleInternshipStudentsAsync(round, eligibility, positionId, now);
    }
    internal Task<int[]> EligibleInternshipStudentsAsync(InternshipRound round, InternshipEligibility eligibility, int? positionId, DateTime now, bool includeUpcoming = false)
    {
        if (!eligibility.Configured || round.Status != "Open" || !includeUpcoming && now < round.RegistrationStart || now > round.RegistrationEnd) return Task.FromResult(Array.Empty<int>());
        return Active.Where(u => u.Student != null && u.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) && u.Student.Class.Major.DepartmentId == round.DepartmentId &&
            u.Student.Gpa != null && u.Student.Gpa >= 0 && u.Student.Gpa <= 4 && u.Student.Gpa >= eligibility.MinimumGpa && u.Student.AccumulatedCredits >= eligibility.MinimumCredits &&
            !db.InternshipPlacements.Any(p => p.StudentId == u.UserId && p.InternshipRoundId == round.InternshipRoundId) &&
            (positionId == null || !db.InternshipApplications.Any(a => a.StudentId == u.UserId && a.PositionId == positionId)))
            .Select(u => u.UserId).ToArrayAsync();
    }
}
