namespace DoAnTotNghiep.Models.ViewModels;

public sealed record RoundReadinessViewModel(string Module, int Id, string Name, string Status, string ConfigurationPath,
    string Eligibility, bool Configured, int Students, int MissingGpa, int ZeroCredits, int MeetingThresholds,
    IReadOnlyList<string> Blockers, IReadOnlyList<string> Warnings, IReadOnlyList<string> Impact)
{
    public bool CanOpen => Blockers.Count == 0;
    public string BackUrl => Module == "Internship" ? "/Admin/InternshipRounds" : "/Admin/ThesisRounds";
}
