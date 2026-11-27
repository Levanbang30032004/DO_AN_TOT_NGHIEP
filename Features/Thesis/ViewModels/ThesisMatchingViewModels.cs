namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public sealed record ThesisMatchingRow(int GroupId, string GroupName, decimal? Gpa, int MemberCount,
    string Outcome, string Reason, int? RegistrationId = null, int? TopicId = null, string? Topic = null,
    int? Priority = null, int? SupervisorId = null, string? Supervisor = null);

public sealed record ThesisMatchingPage(int RoundId, string RoundName, string Version, bool CanConfirm,
    string? BlockReason, IReadOnlyList<ThesisMatchingRow> Rows)
{
    public int Matched => Rows.Count(r => r.Outcome == "Matched");
    public int Preserved => Rows.Count(r => r.Outcome == "Preserved");
    public int Unmatched => Rows.Count - Matched - Preserved;
}
