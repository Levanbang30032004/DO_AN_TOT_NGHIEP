namespace DoAnTotNghiep.Models.Entities;

public partial class TrainingProgramVersion
{
    public int ProgramVersionId {get;set;}
    public int CohortId {get;set;}
    public int MajorId {get;set;}
    public string ProgramCode {get;set;}="";
    public string ProgramName {get;set;}="";
    public int VersionNumber {get;set;}
    public decimal? InternshipCredits {get;set;}
    public decimal? ThesisCredits {get;set;}
    public decimal? TotalCredits {get;private set;}
    public string Status {get;set;}="Draft";
    public string? SourceReference {get;set;}
    public int CreatedByUserId {get;set;}
    public DateTime CreatedAt {get;set;}
    public int? ApprovedByUserId {get;set;}
    public DateTime? ApprovedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public TrainingCohort Cohort {get;set;}=null!;
    public Major Major {get;set;}=null!;
}
