namespace DoAnTotNghiep.Models.Entities;

public partial class TrainingCohort
{
    public int CohortId {get;set;}
    public string CohortCode {get;set;}="";
    public string CohortName {get;set;}="";
    public bool IsActive {get;set;}=true;
    public int CreatedByUserId {get;set;}
    public DateTime CreatedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
}
