using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipDiary
{
    public string? EvidenceFileUrl { get; set; }
    public bool EnterpriseRevisionRequired { get; set; }
    public bool LecturerRevisionRequired { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int DiaryId { get; set; }

    public int PlacementId { get; set; }

    public int WeekNumber { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string TasksPerformed { get; set; } = null!;

    public string? ResultsAchieved { get; set; }

    public string? Difficulties { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string? EnterpriseComment { get; set; }

    public bool IsConfirmedByEnterprise { get; set; }

    public string? LecturerFeedback { get; set; }

    public virtual InternshipPlacement Placement { get; set; } = null!;
}
