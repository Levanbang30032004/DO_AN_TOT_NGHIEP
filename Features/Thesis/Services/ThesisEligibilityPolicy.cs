using DoAnTotNghiep.Features.Shared.Services;
using DoAnTotNghiep.Models.Entities;
using DoAnTotNghiep.Security;

namespace DoAnTotNghiep.Features.Thesis.Services;

using Student = global::DoAnTotNghiep.Models.Entities.Student;

public sealed class ThesisEligibility(int roundId, ICourseEnrollmentSource source, TimeProvider clock)
{
    public const decimal RequiredGpa = CourseEnrollmentEligibility.RequiredGpa;
    public decimal MinimumGpa => RequiredGpa;
    public bool Configured => true; // The owner has approved this fixed rule, independently of opening a round.
    public string Label => CourseEnrollmentEligibility.Label;
    public static bool PassesGpa(decimal? gpa) => CourseEnrollmentEligibility.PassesGpa(gpa);
    internal string EnrollmentVersion(int studentId) => ManagementSupport.Version(new { Enrollment = source.Read(studentId, "Thesis", roundId) });
    public CourseEligibilityAssessment Assess(Student student, int departmentId) =>
        CourseEnrollmentEligibility.Assess(student, "Thesis", roundId, departmentId, source, clock);
    public bool Allows(Student student, int departmentId) => Assess(student, departmentId).CanRegister;
}
public sealed class ThesisEligibilityPolicy
{
    private readonly ICourseEnrollmentSource source;
    private readonly TimeProvider clock;
    // Old GPA/credit configuration cannot override the owner's current course-list rule.
    public ThesisEligibilityPolicy(IConfiguration configuration, ICourseEnrollmentSource? source = null, TimeProvider? clock = null)
    { this.source = source ?? new UnavailableCourseEnrollmentSource(); this.clock = clock ?? TimeProvider.System; }
    public ThesisEligibility ForRound(int roundId) => new(roundId, source, clock);
}
