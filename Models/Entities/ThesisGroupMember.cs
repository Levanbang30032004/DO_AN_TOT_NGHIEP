using System;
using System.Collections.Generic;

namespace DoAnTotNghiep.Models.Entities;

public partial class ThesisGroupMember
{
    public int GroupMemberId { get; set; }

    public int GroupId { get; set; }

    public int ThesisRoundId { get; set; }

    public int StudentId { get; set; }

    public string MemberRole { get; set; } = null!;

    public string MemberStatus { get; set; } = null!;

    public decimal? FinalIndividualScore { get; set; }

    public DateTime JoinedAt { get; set; }

    public DateTime? LeftAt { get; set; }

    public virtual Student Student { get; set; } = null!;

    public virtual ThesisGroup ThesisGroup { get; set; } = null!;
}
