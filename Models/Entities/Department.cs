using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Department
{
    public int DepartmentId { get; set; }

    public string DepartmentCode { get; set; } = null!;

    public string DepartmentName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<InternshipRound> InternshipRounds { get; set; } = new List<InternshipRound>();

    public virtual ICollection<Lecturer> Lecturers { get; set; } = new List<Lecturer>();

    public virtual ICollection<Major> Majors { get; set; } = new List<Major>();

    public virtual ICollection<ThesisRound> ThesisRounds { get; set; } = new List<ThesisRound>();
}
