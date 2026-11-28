namespace DoAnTotNghiep.Models.Entities;

public partial class CourseEnrollment
{
    public int EnrollmentId {get;set;}
    public int StudentId {get;set;}
    public int ScopeId {get;set;}
    public int BatchId {get;set;}
    public int? InternshipRoundId {get;set;}
    public int? ThesisRoundId {get;set;}
    public string RegistrationStatus {get;set;}="Enrolled";
    public byte[] RowVersion {get;set;}=[];
    public Student Student {get;set;}=null!;
    public RoundTrainingScope Scope {get;set;}=null!;
    public CourseEnrollmentBatch Batch {get;set;}=null!;
}
