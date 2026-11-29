using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipPosition
{
    public int PositionId { get; set; }
    public bool AllocationEnabled { get; set; }
    public int? TargetMajorId { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public int InternshipRoundId { get; set; }

    public int CompanyId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Requirements { get; set; } = null!;

    public string? Benefits { get; set; }

    public string? WorkLocation { get; set; }

    public int Quota { get; set; }

    public DateTime Deadline { get; set; }

    public string ApprovalStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual ICollection<InternshipApplication> InternshipApplications { get; set; } = new List<InternshipApplication>();

    public virtual InternshipRound InternshipRound { get; set; } = null!;
}
