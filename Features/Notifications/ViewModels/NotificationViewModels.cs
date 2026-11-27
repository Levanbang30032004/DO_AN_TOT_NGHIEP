namespace DoAnTotNghiep.Features.Notifications.ViewModels;

public sealed record NotificationRow(int Id, string Title, string Message, string? Url, bool Read, DateTime CreatedAt);
public sealed record NotificationSummary(int Unread, IReadOnlyList<NotificationRow> Latest, int LatestId);
public sealed record NotificationPage(IReadOnlyList<NotificationRow> Rows, int Total, int Unread, int Page, bool UnreadOnly)
{
    public int Pages => Math.Max(1, (Total + 19) / 20);
}
