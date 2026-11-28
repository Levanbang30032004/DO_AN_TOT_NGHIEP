using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Student
{
    public int StudentId { get; set; }

    public string StudentCode { get; set; } = null!;

    public int ClassId { get; set; }

    public int? TrainingProgramVersionId { get; set; }

    public virtual TrainingProgramVersion? TrainingProgramVersion { get; set; }

    public decimal? Gpa { get; set; }

    public int AccumulatedCredits { get; set; }

    public string? Skills { get; set; }

    public string? DefaultCvUrl { get; set; }

    public virtual Class Class { get; set; } = null!;

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();

    public virtual ICollection<InternshipApplication> InternshipApplications { get; set; } = new List<InternshipApplication>();

    public virtual ICollection<InternshipPlacement> InternshipPlacements { get; set; } = new List<InternshipPlacement>();

    public virtual User StudentNavigation { get; set; } = null!;

    public virtual ICollection<ThesisGroupMember> ThesisGroupMembers { get; set; } = new List<ThesisGroupMember>();

    public virtual ICollection<ThesisSubmission> ThesisSubmissions { get; set; } = new List<ThesisSubmission>();

    public virtual ICollection<ThesisTopic> ThesisTopics { get; set; } = new List<ThesisTopic>();
}
