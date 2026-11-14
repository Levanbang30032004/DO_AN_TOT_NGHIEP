using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class AuditLog
{
    public long LogId { get; set; }

    public int? ActorUserId { get; set; }

    public string ActionType { get; set; } = null!;

    public string EntityName { get; set; } = null!;

    public string? EntityId { get; set; }

    public string? DetailDescription { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? ActorUser { get; set; }
}
