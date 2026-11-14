using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisGroup
{
    public int GroupId { get; set; }

    public int ThesisRoundId { get; set; }

    public string GroupName { get; set; } = null!;

    public string GroupType { get; set; } = null!;

    public int? SupervisorLecturerId { get; set; }

    public int? ReviewerLecturerId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();

    public virtual Lecturer? ReviewerLecturer { get; set; }

    public virtual Lecturer? SupervisorLecturer { get; set; }

    public virtual ICollection<ThesisGroupMember> ThesisGroupMembers { get; set; } = new List<ThesisGroupMember>();

    public virtual ICollection<ThesisRegistration> ThesisRegistrations { get; set; } = new List<ThesisRegistration>();

    public virtual ThesisRound ThesisRound { get; set; } = null!;

    public virtual ICollection<ThesisSubmission> ThesisSubmissions { get; set; } = new List<ThesisSubmission>();
}
