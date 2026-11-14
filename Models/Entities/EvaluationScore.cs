using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class EvaluationScore
{
    public int ScoreId { get; set; }

    public int EvaluationId { get; set; }

    public int CriteriaId { get; set; }

    public int TemplateId { get; set; }

    public decimal Score { get; set; }

    public string? Note { get; set; }

    public virtual Evaluation Evaluation { get; set; } = null!;

    public virtual RubricCriterion RubricCriterion { get; set; } = null!;
}
