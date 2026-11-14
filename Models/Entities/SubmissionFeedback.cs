using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class SubmissionFeedback
{
    public int FeedbackId { get; set; }

    public int AuthorUserId { get; set; }

    public int? InternshipReportId { get; set; }

    public int? ThesisSubmissionId { get; set; }

    public string FeedbackContent { get; set; } = null!;

    public bool RequireRevision { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User AuthorUser { get; set; } = null!;

    public virtual InternshipReport? InternshipReport { get; set; }

    public virtual ThesisSubmission? ThesisSubmission { get; set; }
}
