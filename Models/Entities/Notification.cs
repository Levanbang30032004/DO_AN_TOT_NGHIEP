using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Notification
{
    public int NotificationId { get; set; }

    public int RecipientUserId { get; set; }

    public string Title { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string? TargetUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User RecipientUser { get; set; } = null!;
}
