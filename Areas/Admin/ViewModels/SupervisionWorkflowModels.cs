using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record SupervisionReply(Guid Id,int LecturerId,string Decision,string Reason,DateTimeOffset At);
public sealed record SupervisionPlanVersion(int Number,SupervisionPreview Preview,DateTimeOffset Created,int CreatedBy,
    DateTimeOffset? Sent,int? SentBy,IReadOnlyList<SupervisionReply> Replies);
public sealed record SupervisionCommitIntent(Guid Id,Guid VersionToken,int Actor,DateTimeOffset At);
public sealed record SupervisionPlan(Guid Id,string Module,int RoundId,int Creator,DateTimeOffset Created,
    string Status,IReadOnlyList<SupervisionPlanVersion> Versions,int Sequence=0,
    SupervisionCommitIntent? Intent=null,DateTimeOffset? CommittedAt=null,string? RecoveryNote=null)
{
    [JsonIgnore] public SupervisionPlanVersion Current=>Versions[^1];
    [JsonIgnore] public string ChainHash{get;init;}="";
    [JsonIgnore] public string RoundName{get;init;}="";
}
public sealed record SupervisionPlanPage(SupervisionPlan Plan,bool SourceCurrent,bool CanCommit,string? Warning)
{
    private int Count(string? decision)=>Plan.Current.Preview.Rows.Where(r=>r.Error==null).Select(r=>r.LecturerId).Distinct().Count(id=>Plan.Current.Replies.LastOrDefault(r=>r.LecturerId==id)?.Decision==decision);
    public int Agreed=>Count("Agree"); public int Requested=>Count("RequestChanges"); public int Waiting=>Count(null);
}
public sealed record LecturerPlanRow(Guid Id,string Module,int RoundId,int Version,int Students,string Status,string? Decision)
{public bool NeedsReply{get;init;}public string RoundName{get;init;}="";}
public sealed record LecturerPlanPage(Guid Id,string Module,int RoundId,int Version,Guid VersionToken,string Status,
    bool CanReply,IReadOnlyList<SupervisionChoice> Students,IReadOnlyList<SupervisionReply> Replies)
{public string RoundName{get;init;}="";}
public sealed class SupervisionPlanCreateForm
{
    public Guid PreviewToken{get;set;}
    public bool ConfirmExcelMapping {get;set;}
}
public class SupervisionPlanActionForm
{
    public int Sequence{get;set;}
}
public sealed class SupervisionPlanEditForm:SupervisionPlanActionForm
{
    [Required,StringLength(500,MinimumLength=3)] public string Reason{get;set;}="";
    [MaxLength(10000)] public SupervisionOverride[] Changes{get;set;}=[];
}
public sealed class SupervisionReplyForm
{
    public Guid VersionToken{get;set;}
    public Guid RequestId{get;set;}
    public Guid? PreviousReply{get;set;}
    public string Decision{get;set;}="Agree";
    [StringLength(1000,ErrorMessage="Lý do không được vượt quá 1.000 ký tự.")] public string? Reason{get;set;}
}
public static class WorkflowText
{
    public static string Status(string value)=>value switch{"Historical"=>"Phiên bản đã thay thế","Draft"=>"Bản nháp","Sent"=>"Đang lấy phản hồi","Committing"=>"Đang đối chiếu lần chốt","Committed"=>"Đã chốt chính thức","RecoveryRequired"=>"Cần khôi phục/đối chiếu",_=>"Cần kiểm tra"};
    public static string Decision(string? value)=>value switch{"Agree"=>"Đồng ý","RequestChanges"=>"Đề nghị điều chỉnh",_=>"Chưa phản hồi"};
}
