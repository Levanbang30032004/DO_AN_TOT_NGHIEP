using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisMilestone
{
    public int MilestoneId { get; set; }

    public int ThesisRoundId { get; set; }

    public string MilestoneName { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime DueDate { get; set; }

    public int OrderIndex { get; set; }

    public virtual ThesisRound ThesisRound { get; set; } = null!;

    public virtual ICollection<ThesisSubmission> ThesisSubmissions { get; set; } = new List<ThesisSubmission>();
}
