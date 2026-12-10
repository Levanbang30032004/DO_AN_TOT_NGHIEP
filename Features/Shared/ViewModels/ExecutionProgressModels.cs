using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Shared.ViewModels;

public sealed class ExecutionFilter
{
    public string Module {get;set;}="All";
    public int? RoundId {get;set;}
    public int? DepartmentId {get;set;}
    public int? MajorId {get;set;}
    public int? ClassId {get;set;}
    public int? LecturerId {get;set;}
    public int? CompanyId {get;set;}
    public string? Status {get;set;}
    public string? Search {get;set;}
    public int Page {get;set;}=1;
}
public sealed class ProgressAppraisalForm
{
    [Required,StringLength(64,MinimumLength=64)] public string Version {get;set;}="";
    [Required,StringLength(1000,MinimumLength=3)] public string Reason {get;set;}="";
}
public sealed record ExecutionVersion(int Number, string Status, DateTime At, string? FileUrl, string? SourceUrl, string? Note, IReadOnlyList<ExecutionFeedback> Feedback);
public sealed record ExecutionFeedback(string Author, string Content, bool Revision, DateTime At);
public sealed record ExecutionTask(string Title,DateTime? Due,string Status,string Detail)
{
    public string Kind { get; init; } = "";
    public DateOnly? Start { get; init; }
    public DateOnly? End { get; init; }
    public bool Current { get; init; }
    public bool IsLate { get; init; }
    public string? Url { get; init; }
    public string? Action { get; init; }
    public string? HistoryUrl { get; init; }
    public string? EvidenceUrl { get; init; }
    public string? Feedback { get; init; }
    public string? Timing { get; init; }
    public IReadOnlyList<ExecutionVersion> Versions { get; init; } = [];
}
public sealed record ExecutionRow(string Module,int Id,int RoundId,string Round,int[] Students,string Code,string Name,string Class,string? Lecturer,string? Company,string? Position,
    DateOnly? Start,DateOnly? End,string Status,int MissingDiaries,int Waiting,int Revisions,int Overdue,bool Ready,bool Appraised,string Reason,string Version,string? WorkUrl,IReadOnlyList<ExecutionTask> Tasks)
{
    public int TotalUnits { get; init; }
    public int SubmittedUnits { get; init; }
    public int ConfirmedUnits { get; init; }
    public int ReportTotal { get; init; }
    public int ReportsSubmitted { get; init; }
    public int ReportsApproved { get; init; }
    public int? Percent => TotalUnits > 0 ? ConfirmedUnits * 100 / TotalUnits : null;
    public int? CurrentWeek { get; init; }
    public int? DaysRemaining { get; init; }
    public string? Topic { get; init; }
    public string? GroupType { get; init; }
    public IReadOnlyList<string> Members { get; init; } = [];
    public string? Contact { get; init; }
    public string? EnterpriseGuide { get; init; }
    public string? CalendarNote { get; init; }
    public string? Defense { get; init; }
    public string? DefenseUrl { get; init; }
    public bool CanExecute { get; init; }
}
public sealed record ExecutionChoice(int Id,string Name);
public sealed record ExecutionPage(ExecutionFilter Filter,string Role,IReadOnlyList<ExecutionRow> Rows,int Total,int Students,int Working,int NotStarted,int Waiting,int Revision,int Overdue,int Appraised,
    IReadOnlyList<ExecutionChoice> Departments,IReadOnlyList<ExecutionChoice> Majors,IReadOnlyList<ExecutionChoice> Classes,IReadOnlyList<ExecutionChoice> Lecturers,IReadOnlyList<ExecutionChoice> Companies,IReadOnlyList<ExecutionChoice> Rounds)
{
    public int Pages=>Math.Max(1,(Total+19)/20);
    public int ScopeRecords { get; init; }
    public int FilteredStudents { get; init; }
    public int Groups { get; init; }
    public int Ready { get; init; }
    public int WaitingRecords { get; init; }
    public int Reports { get; init; }
}
public static class ExecutionText
{
    public static readonly string[] States=["NotStarted","InProgress","Waiting","NeedsRevision","Overdue","Ready","Appraised"];
    public static string State(string value)=>value switch{"NotStarted"=>"Chưa bắt đầu","Future"=>"Chưa đến kỳ","Current"=>"Tuần hiện tại · chưa nộp","NotSubmitted"=>"Chưa nộp","Confirmed"=>"Doanh nghiệp đã xác nhận","Approved"=>"GVHD đã duyệt","RevisionRequired"=>"Cần chỉnh sửa","Submitted"=>"Đã nộp · chờ phản hồi","InProgress"=>"Đang thực hiện","Waiting"=>"Đang chờ phản hồi","NeedsRevision"=>"Cần chỉnh sửa","Overdue"=>"Quá hạn nộp","Ready"=>"Đủ nội dung · chờ thẩm định","Appraised"=>"Đã thẩm định nội dung",_=>value};
    public static string Module(string value)=>value=="Internship"?"Thực tập":value=="Thesis"?"Đồ án tốt nghiệp":"Cả hai học phần";
}
