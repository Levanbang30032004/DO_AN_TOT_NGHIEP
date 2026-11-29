using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class Company
{
    public int CompanyId { get; set; }
    public int? EmployerUserId { get; set; }
    public string PartnershipStatus { get; set; } = "None";
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }

    public string CompanyName { get; set; } = null!;

    public string? TaxCode { get; set; }

    public string? Industry { get; set; }

    public string? Address { get; set; }

    public string? Website { get; set; }

    public string? ContactPerson { get; set; }

    public string? ContactPosition { get; set; }

    public string? Description { get; set; }

    public string VerificationStatus { get; set; } = null!;

    public int? VerifiedByUserId { get; set; }

    public virtual User CompanyNavigation { get; set; } = null!;

    public virtual ICollection<InternshipPlacement> InternshipPlacements { get; set; } = new List<InternshipPlacement>();

    public virtual ICollection<InternshipPosition> InternshipPositions { get; set; } = new List<InternshipPosition>();

    public virtual User? VerifiedByUser { get; set; }
}
