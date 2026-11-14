using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipApplication
{
    public int ApplicationId { get; set; }

    public int PositionId { get; set; }

    public int StudentId { get; set; }

    public string CvFileUrl { get; set; } = null!;

    public string? CoverLetter { get; set; }

    public DateTime AppliedAt { get; set; }

    public string Status { get; set; } = null!;

    public string? EmployerNote { get; set; }

    public virtual InternshipPlacement? InternshipPlacement { get; set; }

    public virtual InternshipPosition Position { get; set; } = null!;

    public virtual Student Student { get; set; } = null!;
}
