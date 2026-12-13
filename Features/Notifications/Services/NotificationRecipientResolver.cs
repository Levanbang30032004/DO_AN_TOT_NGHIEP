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
        if (policy is null) return [];
        var eligibility = policy.ForRound(roundId);
        return await EligibleInternshipStudentsAsync(round, eligibility, positionId, now);
    }
    private IQueryable<Student> InternshipCandidates(InternshipRound round, int? positionId) => db.Students.AsNoTracking()
        .Include(s => s.Class).ThenInclude(c => c.Major)
        .Include(s => s.StudentNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
        .Where(s => s.StudentNavigation.IsActive && s.StudentNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Student) &&
            s.Class.Major.DepartmentId == round.DepartmentId && s.Gpa >= InternshipEligibility.RequiredGpa && s.Gpa <= 4 &&
            !db.InternshipPlacements.Any(p => p.StudentId == s.StudentId && p.InternshipRoundId == round.InternshipRoundId && p.Status != "Dropped") &&
            (positionId == null || !db.InternshipApplications.Any(a => a.StudentId == s.StudentId && a.PositionId == positionId)));
    // Approval has changed the tracked position to Approved inside the existing
    // transaction, before SaveChanges. Use that validated state for the initial
    // announcement; persisted lookups below are used by reminders/supplements.
    internal Task<int[]> EligibleInternshipStudentsForPositionAsync(InternshipPosition position, DateTime now) =>
        policy is null ? Task.FromResult(Array.Empty<int>()) : EligibleInternshipStudentsAsync(
            position.InternshipRound, policy.ForRound(position.InternshipRoundId), position.PositionId, now, position);

    internal async Task<int[]> EligibleInternshipStudentsAsync(InternshipRound round, InternshipEligibility eligibility, int? positionId, DateTime now, InternshipPosition? position = null)
    {
        if (!InternshipSupport.RegistrationOpen(round, now)) return [];
        var candidatesQuery = InternshipCandidates(round, positionId);
        if (positionId.HasValue)
        {
            position ??= await db.InternshipPositions.AsNoTracking().SingleOrDefaultAsync(p => p.PositionId == positionId);
            if (position is null || position.InternshipRoundId != round.InternshipRoundId || position.ApprovalStatus != "Approved" || position.Deadline < now) return [];
            var companies = db.Companies.AsNoTracking().Where(c => c.CompanyId == position.CompanyId && c.VerificationStatus == "Approved" &&
                c.CompanyNavigation.IsActive && c.CompanyNavigation.UserRoles.Any(r => r.Role.RoleCode == AppRoles.Employer));
            if (db.Stage3Enabled) companies = companies.Where(c => c.PartnershipStatus != "Suspended");
            if (!await companies.AnyAsync() || await InternshipCapacity.Seats(db).CountAsync(s => s.PositionId == positionId) >= position.Quota) return [];
            if (db.Stage3Enabled && position.TargetMajorId is int majorId) candidatesQuery = candidatesQuery.Where(s => s.Class.MajorId == majorId);
        }
        var rows = await candidatesQuery.OrderBy(s => s.StudentId).Select(s=>new {
            s.StudentId,s.Gpa,s.ClassId,s.Class.CohortYear,s.Class.MajorId,s.Class.Major.DepartmentId
        }).ToArrayAsync();
        // Policy needs GPA, faculty/cohort and an active Student role, not full Users/password records.
        var candidates=rows.Select(s=>new Student {StudentId=s.StudentId,Gpa=s.Gpa,ClassId=s.ClassId,
            Class=new(){ClassId=s.ClassId,CohortYear=s.CohortYear,MajorId=s.MajorId,Major=new(){MajorId=s.MajorId,DepartmentId=s.DepartmentId}},
            StudentNavigation=new(){UserId=s.StudentId,IsActive=true,UserRoles=[new(){Role=new(){RoleCode=AppRoles.Student}}]}});
        return candidates.Where(s => eligibility.Allows(s, round.DepartmentId)).Select(s => s.StudentId).ToArray();
    }
    // Schedule announcements describe the round, not individual eligibility.
    // Position/deadline reminders above require an accepted course enrollment.
    internal async Task<int[]> InternshipAnnouncementStudentsAsync(InternshipRound round, InternshipEligibility eligibility, DateTime now)
    {
        if (round.Status != "Open" || now > round.RegistrationEnd) return [];
        return await InternshipCandidates(round, null).OrderBy(s => s.StudentId).Select(s=>s.StudentId).ToArrayAsync();
    }
}
