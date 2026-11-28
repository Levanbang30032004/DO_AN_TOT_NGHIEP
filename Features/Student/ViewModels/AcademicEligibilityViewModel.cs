using DoAnTotNghiep.Features.Shared.Services;

namespace DoAnTotNghiep.Features.Student.ViewModels;

public sealed record AcademicRoundChoice(int Id, string Name);
public sealed record StudentTrainingProgram(string Label,decimal? InternshipCredits,decimal? ThesisCredits);
public sealed record AcademicEligibilityViewModel(string Module, int? RoundId, string? RoundName, string StudentCode,
    string StudentName, string ClassName, CourseEligibilityAssessment? Assessment, bool RegistrationOpen,
    IReadOnlyList<AcademicRoundChoice> Rounds)
{
    public StudentTrainingProgram? CurrentProgram {get;init;}
}
