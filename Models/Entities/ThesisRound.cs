using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisRound
{
    public int ThesisRoundId { get; set; }

    public int TermId { get; set; }

    public int DepartmentId { get; set; }

    public string RoundName { get; set; } = null!;

    public int MaxGroupSize { get; set; }

    public DateTime TopicProposalEnd { get; set; }

    public DateTime RegistrationStart { get; set; }

    public DateTime RegistrationEnd { get; set; }

    public DateOnly? DefenseDate { get; set; }

    public string Status { get; set; } = null!;

    public virtual Department Department { get; set; } = null!;

    public virtual AcademicTerm Term { get; set; } = null!;

    public virtual ICollection<ThesisGroup> ThesisGroups { get; set; } = new List<ThesisGroup>();

    public virtual ICollection<ThesisMilestone> ThesisMilestones { get; set; } = new List<ThesisMilestone>();

    public virtual ICollection<ThesisTopic> ThesisTopics { get; set; } = new List<ThesisTopic>();
}
