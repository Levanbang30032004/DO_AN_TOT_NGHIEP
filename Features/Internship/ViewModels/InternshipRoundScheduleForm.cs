using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DoAnTotNghiep.Features.Internship.ViewModels;

public sealed class InternshipRoundScheduleForm
{
    [Required,StringLength(64)] public string Version {get;set;}="";
    [Required,Display(Name="Bắt đầu đăng ký")] public DateTime? RegistrationStart {get;set;}
    [Required,Display(Name="Kết thúc đăng ký")] public DateTime? RegistrationEnd {get;set;}
    [Required,Display(Name="Bắt đầu thực tập")] public DateOnly? Start {get;set;}
    [Required,Display(Name="Kết thúc thực tập")] public DateOnly? End {get;set;}
    [Required,StringLength(500),Display(Name="Lý do / căn cứ điều chỉnh")] public string Reason {get;set;}="";
    [Range(typeof(bool),"true","true",ErrorMessage="Xác nhận đã đối chiếu lịch mới và phạm vi điều chỉnh.")] public bool Confirm {get;set;}
    [BindNever] public InternshipRoundScheduleSnapshot? Current {get;set;}
}
public sealed record InternshipRoundScheduleSnapshot(int Id,string Name,string Status,DateTime RegistrationStart,
    DateTime RegistrationEnd,DateOnly Start,DateOnly End);
