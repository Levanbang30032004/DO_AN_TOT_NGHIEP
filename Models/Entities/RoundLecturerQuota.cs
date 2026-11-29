namespace DoAnTotNghiep.Models.Entities;

public sealed class RoundLecturerQuota
{
    public int QuotaId {get;set;}
    public int? InternshipRoundId {get;set;}
    public int? ThesisRoundId {get;set;}
    public string? DemoCourseReference {get;set;}
    public int? DemoDepartmentId {get;set;}
    public int LecturerId {get;set;}
    public int StudentLimit {get;set;}
    public int UpdatedByUserId {get;set;}
    public DateTime UpdatedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public Lecturer Lecturer {get;set;}=null!;
}
