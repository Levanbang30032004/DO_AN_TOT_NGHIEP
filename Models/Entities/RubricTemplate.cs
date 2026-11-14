using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class RubricTemplate
{
    public int TemplateId { get; set; }

    public string TemplateName { get; set; } = null!;

    public string ModuleType { get; set; } = null!;

    public string EvaluatorType { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();

    public virtual ICollection<RubricCriterion> RubricCriteria { get; set; } = new List<RubricCriterion>();
}
