using DoAnTotNghiep.Data;
using Microsoft.EntityFrameworkCore;

namespace DoAnTotNghiep.Features.Internship.Services;

internal sealed record InternshipPlacementSummary(int Enrolled, int Official, int Applications, int Preferences,
    int SelfFound, int Other, int PendingSelfFound)
{
    internal static async Task<InternshipPlacementSummary> ReadAsync(DoAnDbContext db, int round, int? major = null)
    {
        var enrollment = db.CourseEnrollments.AsNoTracking().Where(e => e.RegistrationStatus == "Enrolled" &&
            e.InternshipRoundId == round && (major == null || e.Student.Class.MajorId == major));
        var official = db.InternshipPlacements.AsNoTracking().Where(p => p.InternshipRoundId == round &&
            (p.Status == "Active" || p.Status == "Completed") && (p.PlacementSource != "School" || p.EmployerDecision == "Accepted") &&
            enrollment.Any(e => e.StudentId == p.StudentId));
        var selfFound = db.SelfFoundInternshipRequests.AsNoTracking().Where(r => r.RoundId == round && enrollment.Any(e => e.StudentId == r.StudentId));
        var counts = await official.Select(p => new
        {
            p.StudentId,
            Channel = selfFound.Any(r => r.Status == "Approved" && r.PlacementId == p.PlacementId) ? "SelfFound" :
                p.PlacementSource == "School" && p.AllocationReason != null && p.AllocationReason.StartsWith("Phân bổ theo NV") ? "Preferences" :
                p.ApplicationId != null ? "Application" : "Other"
        }).Distinct().GroupBy(p => p.Channel).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
        return new(await enrollment.Select(e => e.StudentId).Distinct().CountAsync(), counts.Values.Sum(),
            counts.GetValueOrDefault("Application"), counts.GetValueOrDefault("Preferences"), counts.GetValueOrDefault("SelfFound"),
            counts.GetValueOrDefault("Other"), await selfFound.CountAsync(r => r.Status == "PendingApproval"));
    }
}
