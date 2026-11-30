using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Evaluation
{
    public int EvaluationId { get; set; }
    public string? EvidenceFileUrl {get;set;}
    public int? SupersedesEvaluationId {get;set;}
    public int? DefenseScheduleId {get;set;}
    public int? ThesisEnterpriseAssignmentId {get;set;}

    public int TemplateId { get; set; }

    public int EvaluatorUserId { get; set; }

    public string EvaluationTarget { get; set; } = null!;

    public int? InternshipPlacementId { get; set; }

    public int? ThesisGroupId { get; set; }

    public int? StudentId { get; set; }

    public decimal TotalScore { get; set; }

    public string? GeneralComment { get; set; }

    public DateTime EvaluatedAt { get; set; }

    public virtual ICollection<EvaluationScore> EvaluationScores { get; set; } = new List<EvaluationScore>();

    public virtual User EvaluatorUser { get; set; } = null!;

    public virtual InternshipPlacement? InternshipPlacement { get; set; }

    public virtual Student? Student { get; set; }

    public virtual RubricTemplate Template { get; set; } = null!;

    public virtual ThesisGroup? ThesisGroup { get; set; }
}
