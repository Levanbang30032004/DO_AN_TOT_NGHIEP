namespace DoAnTotNghiep.Models.Entities;

public partial class CourseEnrollmentBatch
{
    public int BatchId {get;set;}
    public long CreationTransactionId {get;private set;}
    public int ScopeId {get;set;}
    public string InputKind {get;set;}="";
    public string SourceReference {get;set;}="";
    public byte[] SourceHash {get;set;}=[];
    public Guid ConfirmationKey {get;set;}
    public byte[] ReferenceFingerprint {get;set;}=[];
    public int ReceivedByUserId {get;set;}
    public DateTime ReceivedAt {get;set;}
    public int ConfirmedByUserId {get;set;}
    public DateTime ConfirmedAt {get;set;}
    public RoundTrainingScope Scope {get;set;}=null!;
}
