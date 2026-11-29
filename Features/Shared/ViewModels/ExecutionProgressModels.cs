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
public sealed record ExecutionTask(string Title,DateTime? Due,string Status,string Detail);
public sealed record ExecutionRow(string Module,int Id,int RoundId,string Round,int[] Students,string Code,string Name,string Class,string? Lecturer,string? Company,string? Position,
    DateOnly? Start,DateOnly? End,string Status,int MissingDiaries,int Waiting,int Revisions,int Overdue,bool Ready,bool Appraised,string Reason,string Version,string? WorkUrl,IReadOnlyList<ExecutionTask> Tasks);
public sealed record ExecutionChoice(int Id,string Name);
public sealed record ExecutionPage(ExecutionFilter Filter,string Role,IReadOnlyList<ExecutionRow> Rows,int Total,int Students,int Working,int NotStarted,int Waiting,int Revision,int Overdue,int Appraised,
    IReadOnlyList<ExecutionChoice> Departments,IReadOnlyList<ExecutionChoice> Majors,IReadOnlyList<ExecutionChoice> Classes,IReadOnlyList<ExecutionChoice> Lecturers,IReadOnlyList<ExecutionChoice> Companies,IReadOnlyList<ExecutionChoice> Rounds)
{
    public int Pages=>Math.Max(1,(Total+19)/20);
}
public static class ExecutionText
{
    public static readonly string[] States=["NotStarted","InProgress","Waiting","NeedsRevision","Overdue","Ready","Appraised"];
    public static string State(string value)=>value switch{"NotStarted"=>"Chưa bắt đầu","InProgress"=>"Đang thực hiện","Waiting"=>"Đang chờ duyệt","NeedsRevision"=>"Cần chỉnh sửa","Overdue"=>"Quá hạn","Ready"=>"Đủ điều kiện thẩm định","Appraised"=>"Đã thẩm định",_=>value};
    public static string Module(string value)=>value=="Internship"?"Thực tập":value=="Thesis"?"Đồ án tốt nghiệp":"Cả hai học phần";
}
