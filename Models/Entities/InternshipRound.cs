using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipRound
{
    public int InternshipRoundId { get; set; }

    public int TermId { get; set; }

    public int DepartmentId { get; set; }

    public string RoundName { get; set; } = null!;

    public DateTime RegistrationStart { get; set; }

    public DateTime RegistrationEnd { get; set; }

    public DateOnly InternshipStart { get; set; }

    public DateOnly InternshipEnd { get; set; }

    public string Status { get; set; } = null!;

    public virtual Department Department { get; set; } = null!;

    public virtual ICollection<InternshipPlacement> InternshipPlacements { get; set; } = new List<InternshipPlacement>();

    public virtual ICollection<InternshipPosition> InternshipPositions { get; set; } = new List<InternshipPosition>();

    public virtual AcademicTerm Term { get; set; } = null!;
}
