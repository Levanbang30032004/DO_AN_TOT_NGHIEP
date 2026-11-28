namespace DoAnTotNghiep.Models.Entities;

public partial class RoundTrainingScope
{
    public int ScopeId {get;set;}
    public int ProgramVersionId {get;set;}
    public int? InternshipRoundId {get;set;}
    public int? ThesisRoundId {get;set;}
    public string SourceReference {get;set;}="";
    public int ApprovedByUserId {get;set;}
    public DateTime ApprovedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public TrainingProgramVersion ProgramVersion {get;set;}=null!;
    public InternshipRound? InternshipRound {get;set;}
    public ThesisRound? ThesisRound {get;set;}
}
