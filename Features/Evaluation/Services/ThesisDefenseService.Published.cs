using DoAnTotNghiep.Features.Evaluation.ViewModels;
using DoAnTotNghiep.Features.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Evaluation.Services;
public sealed partial class ThesisDefenseService
{
    // Read the published context with its original appraisal stamp. Today's GPA
    // is not a new admission decision for an already published course.
    internal async Task<string?> PublicationVersionAsync(int group, int student, string appraisal,
        AppliedGradePolicy policy, IReadOnlyList<ResultComponent> components)
    {
        var g = await db.ThesisGroups.AsNoTracking().Include(g => g.SupervisorLecturer).ThenInclude(l => l!.LecturerNavigation).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .Include(g => g.ThesisGroupMembers).Include(g => g.ThesisRegistrations).ThenInclude(r => r.ThesisTopic).SingleOrDefaultAsync(g => g.GroupId == group);
        if (g == null || g.SupervisorLecturer?.LecturerNavigation.IsActive != true ||
            !g.SupervisorLecturer.LecturerNavigation.UserRoles.Any(r => r.Role.RoleCode == "Lecturer") ||
            g.ThesisRegistrations.Count(r => r.Status == "Approved" && r.ThesisRoundId == g.ThesisRoundId && r.ThesisTopic.ThesisRoundId == g.ThesisRoundId) != 1 ||
            !g.ThesisGroupMembers.Any(m => m.StudentId == student && m.MemberStatus == "Active")) return null;
        var schedule = await db.ThesisDefenseSchedules.AsNoTracking().Include(s => s.Council).ThenInclude(c => c.Members)
            .SingleOrDefaultAsync(s => s.GroupId == group && s.Status != "Cancelled");
        var assignments = await db.ThesisEnterpriseAssignments.AsNoTracking().Include(a => a.StudentMember).Include(a => a.Company)
            .Include(a => a.Employer).ThenInclude(u => u.UserRoles).ThenInclude(r => r.Role)
            .Where(a => a.StudentMember.GroupId == group && a.Status == "Active").OrderBy(a => a.AssignmentId).ToArrayAsync();
        var core = ManagementSupport.Version(new { g.GroupId, g.ThesisRoundId, g.Status, g.SupervisorLecturerId,
            Members = g.ThesisGroupMembers.OrderBy(m => m.StudentId).Select(m => new { m.GroupMemberId, m.StudentId, m.MemberStatus, m.MemberRole }),
            Appraisal = appraisal, Schedule = schedule == null ? null : Version(schedule), Council = schedule == null ? null : Version(schedule.Council) });
        var state = new DefenseState(g, schedule, assignments, null, null, "") { CoreVersion = core };
        if (!assignments.Any(a => a.StudentMember.StudentId == student && Assigned(state, a)) || await CouncilResultAsync(state, student) == null) return null;
        return ManagementSupport.Version(new { Version = StudentVersion(state, student), Policy = policy, Components = components });
    }
}
