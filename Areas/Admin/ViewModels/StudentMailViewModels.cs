using DoAnTotNghiep.Areas.Admin.Services;

namespace DoAnTotNghiep.Areas.Admin.ViewModels;

public sealed record StudentMailRow(StudentMailRecipient Recipient, StudentMailDelivery Delivery);
public sealed record StudentMailHistoryRow(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset? QueuedAt, int Recipients);
public sealed record StudentMailHistory(IReadOnlyList<StudentMailHistoryRow> Rows, int Page, int Pages);
public sealed record StudentMailDetails(Guid Id, bool CanSend, bool WasQueued, int Eligible, int Total, int PasswordsSet,
    IReadOnlyDictionary<StudentMailStatus, int> Counts, IReadOnlyList<StudentMailRow> Rows, int Filtered, int Page,
    int Pages, string? Search, StudentMailStatus? Status)
{
    public static string Label(StudentMailStatus status) => status switch
    {
        StudentMailStatus.Unsent => "Chưa gửi",
        StudentMailStatus.Pending => "Đang chờ",
        StudentMailStatus.Sending => "Đang gửi",
        StudentMailStatus.Accepted => "SMTP đã tiếp nhận",
        StudentMailStatus.Failed => "Gửi thất bại",
        StudentMailStatus.Uncertain => "Chưa xác nhận tiếp nhận",
        StudentMailStatus.Skipped => "Đã bỏ qua",
        _ => "Không xác định"
    };
}
