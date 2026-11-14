using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisTopic
{
    public int TopicId { get; set; }

    public int ThesisRoundId { get; set; }

    public int? LecturerId { get; set; }

    public int? ProposedByStudentId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string? Requirements { get; set; }

    public string? Technologies { get; set; }

    public int MaxGroupCount { get; set; }

    public int MaxStudentsPerGroup { get; set; }

    public string ApprovalStatus { get; set; } = null!;

    public string? DepartmentHeadNote { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Lecturer? Lecturer { get; set; }

    public virtual Student? ProposedByStudent { get; set; }

    public virtual ICollection<ThesisRegistration> ThesisRegistrations { get; set; } = new List<ThesisRegistration>();

    public virtual ThesisRound ThesisRound { get; set; } = null!;
}
