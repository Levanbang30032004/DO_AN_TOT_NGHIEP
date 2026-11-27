using System.ComponentModel.DataAnnotations;

namespace DoAnTotNghiep.Features.Notifications.ViewModels;

public sealed class NotificationBroadcastForm
{
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(3000)] public string Message { get; set; } = "";
    [Required, RegularExpression("^(All|Admin|Student|Lecturer|Employer)$")] public string Audience { get; set; } = "All";
    [StringLength(250)] public string? Url { get; set; }
}
public sealed class NotificationBroadcastConfirmation
{
    [Required, StringLength(15000)] public string Token { get; set; } = "";
}
public sealed record NotificationBroadcastPreview(NotificationBroadcastForm Form, int Count, string Token, DateTime ExpiresAt);
public sealed record NotificationBroadcastHistory(long Id, string? Title, string? Audience, int? Count, DateTime At, bool Verified);
public sealed record NotificationBroadcastPage(IReadOnlyList<NotificationBroadcastHistory> Rows, int Total, int Page)
{
    public int Pages => Math.Max(1, Total == 0 ? 1 : (Total - 1) / 20 + 1);
}
public sealed record NotificationBroadcastResult(int Count, bool AlreadySent);
