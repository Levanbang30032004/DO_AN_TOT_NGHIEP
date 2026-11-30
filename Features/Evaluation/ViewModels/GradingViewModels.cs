using DoAnTotNghiep.Features.Evaluation.Binding;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DoAnTotNghiep.Features.Evaluation.ViewModels;

public sealed class RubricCriterionForm
{
    public int CriteriaId { get; set; }
    [Required(ErrorMessage = "Nhập tên tiêu chí."), StringLength(250, ErrorMessage = "Tên tiêu chí tối đa 250 ký tự.")]
    public string CriteriaName { get; set; } = "";
    [Range(typeof(decimal), "0.01", "10", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Điểm tối đa từ 0,01 đến 10.")]
    [Microsoft.AspNetCore.Mvc.ModelBinder(BinderType = typeof(GradingDecimalBinder))]
    public decimal MaxScore { get; set; } = 10m;
    [Range(typeof(decimal), "0.01", "100", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Trọng số lớn hơn 0 và không quá 100%.")]
    [Microsoft.AspNetCore.Mvc.ModelBinder(BinderType = typeof(GradingDecimalBinder))]
    public decimal WeightPercent { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Thứ tự phải từ 1 trở lên.")]
    public int OrderIndex { get; set; } = 1;
}
public sealed class RubricTemplateForm
{
    [StringLength(300)] public string? SourceReference {get;set;}
    [StringLength(2000)] public string? Guidance {get;set;}
    public bool IsReference {get;set;}
    public int? PreviousTemplateId {get;set;}
    [BindNever] public int Id { get; set; }
    public string? Version { get; set; }
    [Required(ErrorMessage = "Nhập tên mẫu đánh giá."), StringLength(200, ErrorMessage = "Tên mẫu tối đa 200 ký tự.")]
    public string TemplateName { get; set; } = "";
    [Required(ErrorMessage = "Chọn học phần."), RegularExpression("Internship|Thesis", ErrorMessage = "Học phần không hợp lệ.")]
    public string ModuleType { get; set; } = "Internship";
    [Required(ErrorMessage = "Chọn loại người đánh giá."), RegularExpression("Enterprise|InternshipLecturer|ThesisSupervisor|ThesisReviewer|ThesisEnterprise|DefenseCouncil", ErrorMessage = "Loại người đánh giá không hợp lệ.")]
    public string EvaluatorType { get; set; } = "Enterprise";
    public bool IsActive { get; set; } = true;
    [MinLength(1, ErrorMessage = "Cần ít nhất một tiêu chí."), MaxLength(50, ErrorMessage = "Mỗi mẫu tối đa 50 tiêu chí.")]
    public List<RubricCriterionForm> Criteria { get; set; } = [];
}
public sealed class RubricActivationForm
{
    [Required(ErrorMessage = "Biểu mẫu thiếu phiên bản. Vui lòng tải lại.")] public string Version { get; set; } = "";
    public bool IsActive { get; set; }
}
public sealed record RubricCriterionRow(int Id, string Name, decimal MaxScore, decimal Weight, int Order);
public sealed record RubricRow(int Id, string Name, string Module, string EvaluatorType, bool Active, int CriteriaCount, bool Used);
public sealed record RubricDetails(int Id, string Name, string Module, string EvaluatorType, bool Active, bool Used,
    string Version, IReadOnlyList<RubricCriterionRow> Criteria)
{
    public decimal TotalWeight => Criteria.Sum(c => c.Weight);
    public string? SourceReference {get;init;}
    public string? Guidance {get;init;}
    public bool IsReference {get;init;}
    public int Revision {get;init;}=1;
}
public sealed record RubricPage(IReadOnlyList<RubricRow> Rows, int Total, int Page, string? Search)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}
public sealed class EvaluationScoreForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Tiêu chí không hợp lệ.")] public int CriteriaId { get; set; }
    [Required(ErrorMessage = "Nhập điểm cho từng tiêu chí."), Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Điểm từ 0 đến 10.")]
    [Microsoft.AspNetCore.Mvc.ModelBinder(BinderType = typeof(GradingDecimalBinder))]
    public decimal? Score { get; set; }
    [StringLength(300, ErrorMessage = "Ghi chú tiêu chí tối đa 300 ký tự.")]
    public string? Note { get; set; }
}
public sealed class EvaluationForm
{
    public IFormFile? Evidence {get;set;}
    public int? SupersedesEvaluationId {get;set;}
    [StringLength(500)] public string? RevisionReason {get;set;}
    [BindNever,ValidateNever] public string? ProgressSummary {get;set;}
    [Range(1, int.MaxValue, ErrorMessage = "Chọn mẫu đánh giá hợp lệ.")] public int TemplateId { get; set; }
    [Required(ErrorMessage = "Chọn đối tượng đánh giá."), RegularExpression("InternshipStudent|ThesisGroup|ThesisIndividual", ErrorMessage = "Đối tượng đánh giá không hợp lệ.")]
    public string Target { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Đối tượng đánh giá không hợp lệ.")] public int TargetId { get; set; }
    public int? StudentId { get; set; }
    [Required(ErrorMessage = "Biểu mẫu thiếu phiên bản, vui lòng tải lại.")]
    public string Version { get; set; } = "";
    [StringLength(4000, ErrorMessage = "Nhận xét tối đa 4.000 ký tự.")]
    public string? GeneralComment { get; set; }
    [MinLength(1, ErrorMessage = "Cần chấm đủ tiêu chí."), MaxLength(50, ErrorMessage = "Phiếu tối đa 50 tiêu chí.")] public List<EvaluationScoreForm> Scores { get; set; } = [];
    [BindNever, ValidateNever] public EvaluationContext? Context { get; set; }
}
public sealed record EvaluationMember(int Id, string Name, string Code);
public sealed record EvaluationSubject(string Target, int Id, int? StudentId, string Name, string Code, string Round,
    string Module, string EvaluatorType, IReadOnlyList<EvaluationMember> Members, string Version)
{
    public int? DefenseScheduleId {get;init;}
    public int? ThesisEnterpriseAssignmentId {get;init;}
}
public sealed record EvaluationContext(EvaluationSubject Subject, RubricDetails Rubric, string Version);
public sealed record EvaluationSelection(EvaluationSubject Subject, IReadOnlyList<RubricRow> Templates, bool AlreadyEvaluated, int? OwnEvaluationId);
public sealed record EvaluationCaseRow(string Target, int Id, string Name, string Code, string Round, string EvaluatorType);
public sealed record EvaluationHistoryRow(int Id, string Name, string Round, string Template, string EvaluatorType,
    string Target, decimal Total, DateTime EvaluatedAt);
public sealed record EvaluationDashboard(IReadOnlyList<EvaluationCaseRow> Cases, IReadOnlyList<EvaluationHistoryRow> Evaluations,
    int Total, int Page, string Tab, string? Search)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}
public sealed record EvaluationScoreRow(string Name, decimal Score, decimal MaxScore, decimal Weight, string? Note);
public sealed record EvaluationDetails(EvaluationHistoryRow Header, string Evaluator, string? Comment, IReadOnlyList<EvaluationScoreRow> Scores)
{public bool DefenseScope {get;init;}}
public static class GradingText
{
    public static string Module(string code) => code == "Internship" ? "Thực tập" : "Khóa luận";
    public static string Evaluator(string code) => code switch {
        "Enterprise" => "Doanh nghiệp", "InternshipLecturer" => "Giảng viên thực tập",
        "ThesisSupervisor" => "Giảng viên hướng dẫn", "ThesisReviewer" => "Giảng viên phản biện", "ThesisEnterprise"=>"Doanh nghiệp đánh giá đồ án", "DefenseCouncil"=>"Hội đồng bảo vệ", _ => code };
    public static string Target(string code) => code switch { "InternshipStudent" => "Sinh viên thực tập", "ThesisGroup" => "Cả nhóm khóa luận", "ThesisIndividual" => "Cá nhân trong nhóm", _ => code };
}
