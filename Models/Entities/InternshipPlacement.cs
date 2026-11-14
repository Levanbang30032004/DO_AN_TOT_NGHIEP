using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class InternshipPlacement
{
    public int PlacementId { get; set; }

    public int InternshipRoundId { get; set; }

    public int StudentId { get; set; }

    public int? CompanyId { get; set; }

    public int? ApplicationId { get; set; }

    public string? ExternalCompanyName { get; set; }

    public string? ExternalCompanyAddress { get; set; }

    public string? EnterpriseSupervisorName { get; set; }

    public string? EnterpriseSupervisorEmail { get; set; }

    public string? EnterpriseSupervisorPhone { get; set; }

    public int? SupervisorLecturerId { get; set; }

    public string? AcceptanceLetterUrl { get; set; }

    public string? InternshipPlanUrl { get; set; }

    public string Status { get; set; } = null!;

    public decimal? FinalScore { get; set; }

    public virtual InternshipApplication? Application { get; set; }

    public virtual Company? Company { get; set; }

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();

    public virtual ICollection<InternshipDiary> InternshipDiaries { get; set; } = new List<InternshipDiary>();

    public virtual ICollection<InternshipReport> InternshipReports { get; set; } = new List<InternshipReport>();

    public virtual InternshipRound InternshipRound { get; set; } = null!;

    public virtual Student Student { get; set; } = null!;

    public virtual Lecturer? SupervisorLecturer { get; set; }
}
