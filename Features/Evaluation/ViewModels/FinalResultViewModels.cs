using DoAnTotNghiep.Areas.Admin.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DoAnTotNghiep.Features.Evaluation.ViewModels;

public sealed class FinalResultFilter
{
    public string Module { get; set; } = "Internship";
    public string? Search { get; set; }
    public int? DepartmentId { get; set; }
    public int Page { get; set; } = 1;
    public int? RoundId {get;set;}
    public string? Status {get;set;}
}
public sealed record FinalResultSlot
{
    public string Module { get; init; } = "";
    public int Id { get; init; }
    public int StudentId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Round { get; init; } = "";
    public int RoundId { get; init; }
    public int? RegistrationId { get; init; }
    public long AssignmentRevision { get; init; }
    public int DepartmentId { get; init; }
    public int? GroupId { get; init; }
    public string Subject { get; init; } = "";
    public int? FirstEvaluator { get; init; }
    public int? SecondEvaluator { get; init; }
    public string? SecondEvaluatorName {get;init;}
    public bool Eligible { get; init; }
    public decimal? StoredScore { get; init; }
    public string Context { get; init; } = "";
}
public sealed record ResultWeights(decimal First, decimal Second)
{
    public bool Valid => First is > 0 and < 100 && Second is > 0 and < 100 && First + Second == 100 && decimal.Round(First, 2) == First && decimal.Round(Second, 2) == Second;
}
public sealed record ResultCriterion(int Id, string Name, decimal Max, decimal Weight, int Order, [property: JsonRequired] decimal Score, string? Note);
public sealed record ResultComponent(int EvaluationId, string Type, string Target, int EvaluatorId, string Evaluator, string Template,
    [property: JsonRequired] decimal Total, string? Comment, DateTime At, IReadOnlyList<ResultCriterion> Criteria, int? PlacementId, int? GroupId, int? StudentId, int CriteriaCount)
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? EvidenceFileUrl {get;init;}
}
public sealed record FinalResultCalculation(FinalResultSlot Slot, ResultWeights Weights, IReadOnlyList<ResultComponent> Components,
    decimal? Final, string? Reason, string Version, long Revision, bool Published, bool RequiresWithdrawal = false)
{
    public bool Ready => Final.HasValue && Reason is null;
    public Services.AppliedGradePolicy? Policy {get;init;}
    public string? AppraisalVersion {get;init;}
    public bool EligibleForGrading {get;init;}
    public string PolicyLabel=>Policy==null?$"Chính sách lịch sử/cấu hình · {Weights.First:0.##}% + {Weights.Second:0.##}%":$"GV-06 v{Policy.Definition.Version} · DN 50% + GVHD 50% · chính sách triển khai, chưa đối chiếu văn bản trường";
}
public sealed record FinalResultPage(FinalResultFilter Filter, IReadOnlyList<FinalResultCalculation> Rows, IReadOnlyList<ReportChoice> Departments, int Total)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}
public sealed record ResultPublicationHistory(DateTime At, string Actor, string Action, decimal? Final, string? Reason);
public sealed record ResultPreview(FinalResultCalculation Result, string Token, DateTime ExpiresAt, IReadOnlyList<ResultPublicationHistory>? History = null);
public sealed class ResultConfirmation
{
    [Required, StringLength(10000)] public string Token { get; set; } = "";
}
public sealed class ResultWithdrawal
{
    [Required, StringLength(64)] public string Version { get; set; } = "";
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public sealed record PublishedResult(string Module, int Id, string Code, string Name, string Round, string Subject, decimal Final,
    ResultWeights Weights, DateTime PublishedAt, IReadOnlyList<ResultComponent> Components);
