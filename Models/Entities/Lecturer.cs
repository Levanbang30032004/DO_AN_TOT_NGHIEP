using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Lecturer
{
    public int LecturerId { get; set; }

    public string LecturerCode { get; set; } = null!;

    public int DepartmentId { get; set; }

    public string? AcademicDegree { get; set; }

    public string? Specialization { get; set; }

    public int MaxInternshipQuota { get; set; }

    public int MaxThesisQuota { get; set; }

    public virtual Department Department { get; set; } = null!;

    public virtual ICollection<InternshipPlacement> InternshipPlacements { get; set; } = new List<InternshipPlacement>();

    public virtual User LecturerNavigation { get; set; } = null!;

    public virtual ICollection<ThesisGroup> ThesisGroupReviewerLecturers { get; set; } = new List<ThesisGroup>();

    public virtual ICollection<ThesisGroup> ThesisGroupSupervisorLecturers { get; set; } = new List<ThesisGroup>();

    public virtual ICollection<ThesisTopic> ThesisTopics { get; set; } = new List<ThesisTopic>();
}
