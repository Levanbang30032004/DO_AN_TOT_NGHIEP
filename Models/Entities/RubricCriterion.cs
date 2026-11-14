using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class RubricCriterion
{
    public int CriteriaId { get; set; }

    public int TemplateId { get; set; }

    public string CriteriaName { get; set; } = null!;

    public decimal MaxScore { get; set; }

    public decimal WeightPercent { get; set; }

    public int OrderIndex { get; set; }

    public virtual ICollection<EvaluationScore> EvaluationScores { get; set; } = new List<EvaluationScore>();

    public virtual RubricTemplate Template { get; set; } = null!;
}
