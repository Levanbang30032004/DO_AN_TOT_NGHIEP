using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipReport
{
    public int ReportId { get; set; }

    public int PlacementId { get; set; }

    public string ReportType { get; set; } = null!;

    public int VersionNumber { get; set; }

    public string FileUrl { get; set; } = null!;

    public string? StudentNote { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string Status { get; set; } = null!;

    public virtual InternshipPlacement Placement { get; set; } = null!;

    public virtual ICollection<SubmissionFeedback> SubmissionFeedbacks { get; set; } = new List<SubmissionFeedback>();
}
