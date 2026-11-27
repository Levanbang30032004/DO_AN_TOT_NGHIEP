using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Thesis.ViewModels;

public sealed class ThesisGroupCreateForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Hãy chọn đợt khóa luận.")]
    public int RoundId { get; set; }
    [Required(ErrorMessage = "Nhập tên nhóm."), StringLength(150, ErrorMessage = "Tên nhóm tối đa 150 ký tự.")]
    [Display(Name = "Tên nhóm")]
    public string Name { get; set; } = "";
    [Required, RegularExpression("^(Group|Individual)$", ErrorMessage = "Hình thức nhóm không hợp lệ.")]
    [Display(Name = "Hình thức")]
    public string GroupType { get; set; } = "Group";
}
public sealed class ThesisGroupActionForm
{
    [Required(ErrorMessage = "Hãy tải lại trang trước khi thao tác."), StringLength(64, MinimumLength = 64)]
    public string Version { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Hãy chọn thành viên đang hoạt động.")]
    public int? SuccessorStudentId { get; set; }
}
public sealed class ThesisGroupInviteForm
{
    [Required(ErrorMessage = "Hãy tải lại trang trước khi thao tác."), StringLength(64, MinimumLength = 64)]
    public string Version { get; set; } = "";
    [Required(ErrorMessage = "Nhập mã sinh viên cần mời."), StringLength(30, ErrorMessage = "Mã sinh viên tối đa 30 ký tự.")]
    [Display(Name = "Mã sinh viên")]
    public string StudentCode { get; set; } = "";
}
public sealed record ThesisGroupRoundChoice(int Id, string Name, string Status);
public sealed record ThesisGroupInvitation(int GroupId, string Name, string Version, bool CanAccept);
public sealed record ThesisGroupMemberRow(int StudentId, string Name, bool IsLeader, bool AccountActive);
public sealed record ThesisGroupPage(IReadOnlyList<ThesisGroupRoundChoice> Rounds, int? RoundId, string? RoundName,
    string Eligibility, DateTime? Start, DateTime? End, int MaxGroupSize, bool CanCreate,
    int? OwnGroupId, IReadOnlyList<ThesisGroupInvitation> Invitations, int Total, int Page, ThesisGroupCreateForm Create)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
public sealed record ThesisGroupDetails(int Id, int RoundId, string Name, string RoundName, string GroupType,
    string Status, string Version, IReadOnlyList<ThesisGroupMemberRow> Members, int StudentId,
    bool IsLeader, bool CanLeave, bool CanTransfer, bool CanInvite, IReadOnlyList<string> PendingInvites, string Eligibility);
