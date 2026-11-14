using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Class
{
    public int ClassId { get; set; }

    public int MajorId { get; set; }

    public string ClassName { get; set; } = null!;

    public string? CohortYear { get; set; }

    public virtual Major Major { get; set; } = null!;

    public virtual ICollection<Student> Students { get; set; } = new List<Student>();
}
