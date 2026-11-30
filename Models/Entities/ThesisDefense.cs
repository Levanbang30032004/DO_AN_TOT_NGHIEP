namespace DoAnTotNghiep.Models.Entities;

public sealed class DefenseCouncil
{
    public int CouncilId {get;set;}
    public int ThesisRoundId {get;set;}
    public string CouncilName {get;set;}="";
    public string Status {get;set;}="Draft";
    public string ConflictRule {get;set;}="";
    public string SourceReference {get;set;}="";
    public int CreatedByUserId {get;set;}
    public DateTime CreatedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public ThesisRound Round {get;set;}=null!;
    public ICollection<DefenseCouncilMember> Members {get;set;}=[];
}
public sealed class DefenseCouncilMember
{
    public int MemberId {get;set;}
    public int CouncilId {get;set;}
    public int LecturerId {get;set;}
    public string RoleLabel {get;set;}="";
    public bool IsActive {get;set;}
    public bool RequiredToScore {get;set;}
    public bool CanConfirm {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public DefenseCouncil Council {get;set;}=null!;
    public Lecturer Lecturer {get;set;}=null!;
}
public sealed class ThesisDefenseSchedule
{
    public int ScheduleId {get;set;}
    public int CouncilId {get;set;}
    public int ThesisRoundId {get;set;}
    public int GroupId {get;set;}
    public DateTime StartUtc {get;set;}
    public DateTime EndUtc {get;set;}
    public string RoomCode {get;set;}="";
    public string Location {get;set;}="";
    public string Status {get;set;}="Confirmed";
    public int ConfirmedByUserId {get;set;}
    public DateTime ConfirmedAt {get;set;}
    public DateTime? PublishedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public DefenseCouncil Council {get;set;}=null!;
    public ThesisGroup Group {get;set;}=null!;
}
public sealed class ThesisEnterpriseAssignment
{
    public int AssignmentId {get;set;}
    public int GroupMemberId {get;set;}
    public int CompanyId {get;set;}
    public int EmployerUserId {get;set;}
    public string SourceReference {get;set;}="";
    public string Status {get;set;}="Active";
    public int ConfirmedByUserId {get;set;}
    public DateTime ConfirmedAt {get;set;}
    public byte[] RowVersion {get;set;}=[];
    public ThesisGroupMember StudentMember {get;set;}=null!;
    public Company Company {get;set;}=null!;
    public User Employer {get;set;}=null!;
}
