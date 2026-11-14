using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Major
{
    public int MajorId { get; set; }

    public int DepartmentId { get; set; }

    public string MajorCode { get; set; } = null!;

    public string MajorName { get; set; } = null!;

    public virtual ICollection<Class> Classes { get; set; } = new List<Class>();

    public virtual Department Department { get; set; } = null!;
}
