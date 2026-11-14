using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisRegistration
{
    public int RegistrationId { get; set; }

    public int ThesisRoundId { get; set; }

    public int GroupId { get; set; }

    public int TopicId { get; set; }

    public int PriorityOrder { get; set; }

    public int? LecturerPreferenceRank { get; set; }

    public string Status { get; set; } = null!;

    public DateTime RegisteredAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public virtual ThesisGroup ThesisGroup { get; set; } = null!;

    public virtual ThesisTopic ThesisTopic { get; set; } = null!;
}
