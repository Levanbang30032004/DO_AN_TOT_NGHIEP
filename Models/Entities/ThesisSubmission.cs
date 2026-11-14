using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisSubmission
{
    public int SubmissionId { get; set; }

    public int ThesisRoundId { get; set; }

    public int GroupId { get; set; }

    public int MilestoneId { get; set; }

    public int SubmittedByStudentId { get; set; }

    public int VersionNumber { get; set; }

    public string ReportFileUrl { get; set; } = null!;

    public string? SourceCodeUrl { get; set; }

    public string? ChangeLogNote { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string Status { get; set; } = null!;

    public virtual ICollection<SubmissionFeedback> SubmissionFeedbacks { get; set; } = new List<SubmissionFeedback>();

    public virtual Student SubmittedByStudent { get; set; } = null!;

    public virtual ThesisGroup ThesisGroup { get; set; } = null!;

    public virtual ThesisMilestone ThesisMilestone { get; set; } = null!;
}
