using DoAnTotNghiep.Features.Thesis.Services;
namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record RoundReadinessViewModel(string Module, int Id, string Name, string Status, string ConfigurationPath,
    string Eligibility, bool Configured, int Students, int MissingGpa, int ZeroCredits, int MeetingThresholds,
    IReadOnlyList<string> Blockers, IReadOnlyList<string> Warnings, IReadOnlyList<string> Impact)
{
    public DateTime RegistrationStartUtc { get; init; }
    public DateTime RegistrationEndUtc { get; init; }
    public DateOnly? DefenseDate { get; init; }
    public DoAnTotNghiep.Features.Thesis.ViewModels.ThesisRoundTransition? Transition { get; init; }
    public int BelowGpa { get; init; }
    public int GpaPassed { get; init; }
    public int EnrollmentUnavailable { get; init; }
    public int EnrolledStudents { get; init; }
    public int MissingEnrollment { get; init; }
    public int OfficiallyEligible { get; init; }
    public int Ineligible { get; init; }
    public string? AcademicSearch { get; init; }
    public IReadOnlyList<AcademicStudentRow> InternshipAcademicRows { get; init; } = [];
    public string? AcademicFilter { get; init; }
    public int AcademicPage { get; init; } = 1;
    public int AcademicTotal { get; init; }
    public IReadOnlyList<AcademicStudentRow> AcademicRows { get; init; } = [];
    public bool CanOpen => Blockers.Count == 0;
    public string BackUrl => Module == "Internship" ? "/Admin/InternshipRounds" : "/Admin/ThesisRounds";
}
public sealed record AcademicStudentRow(string StudentCode, string Name, string ClassName, DoAnTotNghiep.Features.Shared.Services.CourseEligibilityAssessment Assessment);
