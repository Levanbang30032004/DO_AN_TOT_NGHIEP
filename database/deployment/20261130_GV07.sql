-- Reviewed GV07 scope: four tables, two nullable Evaluation columns. No business seed.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51600,'GV07 requires a protected deployment transaction.',1;
IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129') THROW 51600,'Unapproved GV07 target.',1;
IF OBJECT_ID('dbo.DefenseCouncils') IS NOT NULL OR COL_LENGTH('dbo.Evaluations','DefenseScheduleId') IS NOT NULL THROW 51600,'GV07 already or partially installed.',1;
CREATE TABLE dbo.DefenseCouncils(
 CouncilId int IDENTITY PRIMARY KEY,ThesisRoundId int NOT NULL,CouncilName nvarchar(150) NOT NULL,
 Status varchar(20) NOT NULL,ConflictRule varchar(30) NOT NULL,SourceReference nvarchar(300) NOT NULL,
 CreatedByUserId int NOT NULL,CreatedAt datetime2(7) NOT NULL,RowVersion rowversion,
 CONSTRAINT UQ_GV07_CouncilRound UNIQUE(CouncilId,ThesisRoundId),
 CONSTRAINT FK_GV07_CouncilRound FOREIGN KEY(ThesisRoundId) REFERENCES dbo.ThesisRounds(ThesisRoundId),
 CONSTRAINT FK_GV07_CouncilCreator FOREIGN KEY(CreatedByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV07_CouncilStatus CHECK(Status IN ('Draft','Active','Closed')),
 CONSTRAINT CK_GV07_Conflict CHECK(ConflictRule IN ('AllowSupervisor','ExcludeSupervisor')),
 CONSTRAINT CK_GV07_CouncilText CHECK(LEN(LTRIM(RTRIM(CouncilName)))>0 AND LEN(LTRIM(RTRIM(SourceReference)))>0));
CREATE TABLE dbo.DefenseCouncilMembers(
 MemberId int IDENTITY PRIMARY KEY,CouncilId int NOT NULL,LecturerId int NOT NULL,RoleLabel nvarchar(80) NOT NULL,
 IsActive bit NOT NULL,RequiredToScore bit NOT NULL,CanConfirm bit NOT NULL,RowVersion rowversion,
 CONSTRAINT FK_GV07_MemberCouncil FOREIGN KEY(CouncilId) REFERENCES dbo.DefenseCouncils(CouncilId),
 CONSTRAINT FK_GV07_MemberLecturer FOREIGN KEY(LecturerId) REFERENCES dbo.Lecturers(LecturerId),
 CONSTRAINT CK_GV07_MemberRole CHECK(LEN(LTRIM(RTRIM(RoleLabel)))>0));
CREATE UNIQUE INDEX UX_GV07_ActiveMember ON dbo.DefenseCouncilMembers(CouncilId,LecturerId) WHERE IsActive=1;
CREATE TABLE dbo.ThesisDefenseSchedules(
 ScheduleId int IDENTITY PRIMARY KEY,CouncilId int NOT NULL,ThesisRoundId int NOT NULL,GroupId int NOT NULL,
 StartUtc datetime2(7) NOT NULL,EndUtc datetime2(7) NOT NULL,RoomCode nvarchar(60) NOT NULL,Location nvarchar(300) NOT NULL,
 Status varchar(20) NOT NULL,ConfirmedByUserId int NOT NULL,ConfirmedAt datetime2(7) NOT NULL,PublishedAt datetime2(7) NULL,RowVersion rowversion,
 CONSTRAINT UQ_GV07_ScheduleGroup UNIQUE(ScheduleId,GroupId),
 CONSTRAINT FK_GV07_ScheduleCouncil FOREIGN KEY(CouncilId,ThesisRoundId) REFERENCES dbo.DefenseCouncils(CouncilId,ThesisRoundId),
 CONSTRAINT FK_GV07_ScheduleGroup FOREIGN KEY(GroupId,ThesisRoundId) REFERENCES dbo.ThesisGroups(GroupId,ThesisRoundId),
 CONSTRAINT FK_GV07_ScheduleCreator FOREIGN KEY(ConfirmedByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV07_ScheduleTime CHECK(EndUtc>StartUtc),
 CONSTRAINT CK_GV07_ScheduleStatus CHECK(Status IN ('Confirmed','Published','Cancelled')),
 CONSTRAINT CK_GV07_Publication CHECK((Status='Published' AND PublishedAt IS NOT NULL) OR Status<>'Published'),
 CONSTRAINT CK_GV07_Room CHECK(LEN(RoomCode)>0 AND RoomCode=LTRIM(RTRIM(RoomCode)) AND RoomCode NOT LIKE '% %' AND LEN(LTRIM(RTRIM(Location)))>0));
CREATE UNIQUE INDEX UX_GV07_LiveSchedule ON dbo.ThesisDefenseSchedules(GroupId) WHERE Status<>'Cancelled';
CREATE INDEX IX_GV07_ScheduleTime ON dbo.ThesisDefenseSchedules(StartUtc,EndUtc) INCLUDE(CouncilId,RoomCode,Status);
CREATE TABLE dbo.ThesisEnterpriseAssignments(
 AssignmentId int IDENTITY PRIMARY KEY,GroupMemberId int NOT NULL,CompanyId int NOT NULL,EmployerUserId int NOT NULL,
 SourceReference nvarchar(300) NOT NULL,Status varchar(20) NOT NULL,ConfirmedByUserId int NOT NULL,ConfirmedAt datetime2(7) NOT NULL,RowVersion rowversion,
 CONSTRAINT FK_GV07_EnterpriseStudent FOREIGN KEY(GroupMemberId) REFERENCES dbo.ThesisGroupMembers(GroupMemberId),
 CONSTRAINT FK_GV07_EnterpriseCompany FOREIGN KEY(CompanyId) REFERENCES dbo.Companies(CompanyId),
 CONSTRAINT FK_GV07_EnterpriseEmployer FOREIGN KEY(EmployerUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT FK_GV07_EnterpriseCreator FOREIGN KEY(ConfirmedByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV07_EnterpriseStatus CHECK(Status IN ('Active','Revoked')),
 CONSTRAINT CK_GV07_EnterpriseSource CHECK(LEN(LTRIM(RTRIM(SourceReference)))>0));
CREATE UNIQUE INDEX UX_GV07_ActiveEnterprise ON dbo.ThesisEnterpriseAssignments(GroupMemberId) WHERE Status='Active';
ALTER TABLE dbo.Evaluations ADD DefenseScheduleId int NULL,ThesisEnterpriseAssignmentId int NULL;
GO
ALTER TABLE dbo.Evaluations ADD
 CONSTRAINT FK_GV07_EvaluationSchedule FOREIGN KEY(DefenseScheduleId,ThesisGroupId) REFERENCES dbo.ThesisDefenseSchedules(ScheduleId,GroupId),
 CONSTRAINT FK_GV07_EvaluationEnterprise FOREIGN KEY(ThesisEnterpriseAssignmentId) REFERENCES dbo.ThesisEnterpriseAssignments(AssignmentId),
 CONSTRAINT CK_GV07_IndividualCard CHECK((DefenseScheduleId IS NULL AND ThesisEnterpriseAssignmentId IS NULL) OR (DefenseScheduleId IS NOT NULL AND EvaluationTarget='ThesisIndividual' AND StudentId IS NOT NULL));
DROP INDEX UQ_Eval_ThesisStudent_ByEvaluator ON dbo.Evaluations;
CREATE UNIQUE INDEX UQ_Eval_ThesisStudent_ByEvaluator ON dbo.Evaluations(ThesisGroupId,StudentId,EvaluatorUserId,TemplateId,DefenseScheduleId,ThesisEnterpriseAssignmentId,SupersedesEvaluationId) WHERE EvaluationTarget='ThesisIndividual';
DECLARE @constraint sysname=(SELECT name FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.RubricTemplates') AND definition LIKE '%EvaluatorType%');
IF @constraint IS NULL THROW 51600,'Missing original evaluator constraint.',1;
DECLARE @dropConstraint nvarchar(max)='ALTER TABLE dbo.RubricTemplates DROP CONSTRAINT '+QUOTENAME(@constraint);
EXEC sys.sp_executesql @dropConstraint;
ALTER TABLE dbo.RubricTemplates ADD CONSTRAINT CK_GV07_RubricEvaluator CHECK(EvaluatorType IN ('Enterprise','InternshipLecturer','ThesisSupervisor','ThesisReviewer','ThesisEnterprise','DefenseCouncil'));
ALTER TABLE dbo.RubricTemplates ADD CONSTRAINT CK_GV07_RubricModule CHECK(EvaluatorType NOT IN ('ThesisEnterprise','DefenseCouncil') OR ModuleType='Thesis');
GO
CREATE TRIGGER dbo.TR_GV07_Schedule ON dbo.ThesisDefenseSchedules AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;DECLARE @guard int;SELECT @guard=RoleId FROM dbo.Roles WITH(UPDLOCK,HOLDLOCK) WHERE RoleCode='Admin';
 IF EXISTS(SELECT 1 FROM deleted d WHERE EXISTS(SELECT 1 FROM dbo.Evaluations e WHERE e.DefenseScheduleId=d.ScheduleId)) THROW 51601,'A scored defense schedule is immutable.',1;
 IF EXISTS(SELECT 1 FROM inserted s JOIN dbo.DefenseCouncils c ON c.CouncilId=s.CouncilId WHERE s.Status<>'Cancelled' AND
  (c.Status<>'Active' OR NOT EXISTS(SELECT 1 FROM dbo.DefenseCouncilMembers m WHERE m.CouncilId=c.CouncilId AND m.IsActive=1 AND m.RequiredToScore=1)
   OR NOT EXISTS(SELECT 1 FROM dbo.DefenseCouncilMembers m WHERE m.CouncilId=c.CouncilId AND m.IsActive=1 AND m.CanConfirm=1))) THROW 51601,'Council composition/authority is not configured.',1;
 IF EXISTS(SELECT 1 FROM dbo.ThesisDefenseSchedules a WITH(UPDLOCK,HOLDLOCK) JOIN dbo.ThesisDefenseSchedules b WITH(UPDLOCK,HOLDLOCK) ON a.ScheduleId<b.ScheduleId AND a.StartUtc<b.EndUtc AND b.StartUtc<a.EndUtc
  WHERE a.Status<>'Cancelled' AND b.Status<>'Cancelled' AND (a.RoomCode=b.RoomCode OR a.CouncilId=b.CouncilId OR EXISTS(SELECT 1 FROM dbo.DefenseCouncilMembers x JOIN dbo.DefenseCouncilMembers y ON y.LecturerId=x.LecturerId WHERE x.CouncilId=a.CouncilId AND y.CouncilId=b.CouncilId AND x.IsActive=1 AND y.IsActive=1))) THROW 51601,'Room/council/member time collision.',1;
 IF EXISTS(SELECT 1 FROM inserted s JOIN dbo.DefenseCouncils c ON c.CouncilId=s.CouncilId JOIN dbo.ThesisGroups g ON g.GroupId=s.GroupId JOIN dbo.DefenseCouncilMembers m ON m.CouncilId=c.CouncilId AND m.IsActive=1 WHERE s.Status<>'Cancelled' AND
  ((c.ConflictRule='ExcludeSupervisor' AND m.LecturerId=g.SupervisorLecturerId) OR EXISTS(SELECT 1 FROM dbo.ThesisGroupMembers gm WHERE gm.GroupId=g.GroupId AND gm.MemberStatus='Active' AND gm.StudentId=m.LecturerId))) THROW 51601,'Council conflict of interest.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV07_CouncilMembers ON dbo.DefenseCouncilMembers AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;DECLARE @guard int;SELECT @guard=RoleId FROM dbo.Roles WITH(UPDLOCK,HOLDLOCK) WHERE RoleCode='Admin';
 IF EXISTS(SELECT 1 FROM (SELECT CouncilId FROM inserted UNION SELECT CouncilId FROM deleted) ids JOIN dbo.ThesisDefenseSchedules s ON s.CouncilId=ids.CouncilId WHERE s.Status<>'Cancelled') THROW 51602,'Council roster freezes once scheduled; cancel unscored schedules before editing.',1;
 IF EXISTS(SELECT 1 FROM inserted m JOIN dbo.Users u ON u.UserId=m.LecturerId WHERE m.IsActive=1 AND (u.IsActive=0 OR NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=u.UserId AND r.RoleCode='Lecturer'))) THROW 51602,'Council members require active Lecturer accounts.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV07_Council ON dbo.DefenseCouncils AFTER UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted d JOIN dbo.ThesisDefenseSchedules s ON s.CouncilId=d.CouncilId WHERE s.Status<>'Cancelled') THROW 51602,'A scheduled council is immutable.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV07_EnterpriseAssignment ON dbo.ThesisEnterpriseAssignments AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;DECLARE @guard int;SELECT @guard=RoleId FROM dbo.Roles WITH(UPDLOCK,HOLDLOCK) WHERE RoleCode='Admin';
 IF EXISTS(SELECT 1 FROM inserted a JOIN dbo.Companies c ON c.CompanyId=a.CompanyId JOIN dbo.Users u ON u.UserId=a.EmployerUserId JOIN dbo.ThesisGroupMembers gm ON gm.GroupMemberId=a.GroupMemberId WHERE a.Status='Active' AND
  (c.EmployerUserId IS NULL OR c.EmployerUserId<>a.EmployerUserId OR c.VerificationStatus<>'Approved' OR u.IsActive=0 OR gm.MemberStatus<>'Active' OR gm.StudentId=u.UserId OR NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=u.UserId AND r.RoleCode='Employer'))) THROW 51603,'Invalid independent thesis enterprise assignment.',1;
 IF EXISTS(SELECT 1 FROM deleted d JOIN dbo.ThesisGroupMembers gm ON gm.GroupMemberId=d.GroupMemberId WHERE gm.FinalIndividualScore IS NOT NULL) THROW 51603,'Withdraw publication before changing its assignment.',1;
 IF EXISTS(SELECT 1 FROM deleted d JOIN inserted i ON i.AssignmentId=d.AssignmentId WHERE i.GroupMemberId<>d.GroupMemberId OR i.CompanyId<>d.CompanyId OR i.EmployerUserId<>d.EmployerUserId OR i.SourceReference<>d.SourceReference) THROW 51603,'Retain assignment history; revoke and create a successor.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV07_EvaluationScope ON dbo.Evaluations AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM deleted WHERE DefenseScheduleId IS NOT NULL) THROW 51604,'GV07 scorecards are immutable; create a successor.',1;
 IF EXISTS(SELECT 1 FROM inserted e JOIN dbo.RubricTemplates t ON t.TemplateId=e.TemplateId WHERE t.EvaluatorType IN ('ThesisEnterprise','DefenseCouncil') AND (t.ModuleType<>'Thesis' OR e.DefenseScheduleId IS NULL)) THROW 51604,'GV07 evaluator requires a thesis defense scope.',1;
 IF EXISTS(SELECT 1 FROM inserted e JOIN dbo.RubricTemplates t ON t.TemplateId=e.TemplateId JOIN dbo.ThesisDefenseSchedules s ON s.ScheduleId=e.DefenseScheduleId JOIN dbo.ThesisGroups g ON g.GroupId=s.GroupId
  WHERE t.ModuleType<>'Thesis' OR s.Status<>'Published' OR NOT EXISTS(SELECT 1 FROM dbo.ThesisGroupMembers gm WHERE gm.GroupId=s.GroupId AND gm.StudentId=e.StudentId AND gm.MemberStatus='Active') OR
  NOT((t.EvaluatorType='ThesisSupervisor' AND e.EvaluatorUserId=g.SupervisorLecturerId AND e.ThesisEnterpriseAssignmentId IS NULL) OR
      (t.EvaluatorType='DefenseCouncil' AND e.ThesisEnterpriseAssignmentId IS NULL AND EXISTS(SELECT 1 FROM dbo.DefenseCouncilMembers m WHERE m.CouncilId=s.CouncilId AND m.LecturerId=e.EvaluatorUserId AND m.IsActive=1)) OR
      (t.EvaluatorType='ThesisEnterprise' AND EXISTS(SELECT 1 FROM dbo.ThesisEnterpriseAssignments a JOIN dbo.ThesisGroupMembers gm ON gm.GroupMemberId=a.GroupMemberId WHERE a.AssignmentId=e.ThesisEnterpriseAssignmentId AND a.Status='Active' AND a.EmployerUserId=e.EvaluatorUserId AND gm.StudentId=e.StudentId AND gm.GroupId=s.GroupId)))) THROW 51604,'Evaluator is outside the official defense/enterprise scope.',1;
END;
