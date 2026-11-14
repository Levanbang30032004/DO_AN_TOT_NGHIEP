using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class AcademicTerm
{
    public int TermId { get; set; }

    public string AcademicYear { get; set; } = null!;

    public int Semester { get; set; }

    public string TermName { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public bool IsCurrent { get; set; }

    public virtual ICollection<InternshipRound> InternshipRounds { get; set; } = new List<InternshipRound>();

    public virtual ICollection<ThesisRound> ThesisRounds { get; set; } = new List<ThesisRound>();
}
