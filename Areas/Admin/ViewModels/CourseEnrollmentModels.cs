namespace DoAnTotNghiep.Areas.Admin.ViewModels;
public sealed record CourseEnrollmentReceipt(int BatchId,string Module,int RoundId);

public sealed record OfficialEnrollmentRow(int Id,string Code,string Name,string ClassName,string Cohort,string Program,
    decimal? InternshipCredits,decimal? ThesisCredits,decimal? Gpa,string Status,int BatchId,string Source,DateTime AcceptedAt);
public sealed record OfficialEnrollmentPage(string Module,int RoundId,string? Search,string? Status,int Page,int Total,
    IReadOnlyList<OfficialEnrollmentRow> Rows,IReadOnlyList<CoursePreparationRound> Rounds)
{public int Pages=>Math.Max(1,(Total+19)/20);}
