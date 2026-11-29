-- Database First, additive GV-03. Execute inside the deployment transaction only.
-- Full metadata baseline is verified by scripts/deploy-gv03.ps1 before this batch.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51200,'GV03 requires an explicit deployment transaction.',1;
IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')
 THROW 51200,'Unapproved GV03 database.',1;
IF COL_LENGTH('dbo.CourseEnrollments','SupervisorLecturerId') IS NOT NULL
 THROW 51200,'GV03 is already installed or partially installed; inspect metadata.',1;
ALTER TABLE dbo.CourseEnrollments ADD
 SupervisorLecturerId int NULL,
 AssignedByUserId int NULL,
 AssignedAt datetime2(7) NULL,
 AssignmentSource varchar(12) NULL,
 AssignmentReason nvarchar(500) NULL,
 AssignmentReference nvarchar(300) NULL;
GO
ALTER TABLE dbo.CourseEnrollments ADD
 CONSTRAINT FK_GV03_Enrollment_Lecturer FOREIGN KEY(SupervisorLecturerId) REFERENCES dbo.Lecturers(LecturerId),
 CONSTRAINT FK_GV03_Enrollment_Actor FOREIGN KEY(AssignedByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV03_Assignment CHECK (
  (SupervisorLecturerId IS NULL AND AssignedByUserId IS NULL AND AssignedAt IS NULL AND AssignmentSource IS NULL AND AssignmentReason IS NULL AND AssignmentReference IS NULL)
  OR (SupervisorLecturerId IS NOT NULL AND AssignedByUserId IS NOT NULL AND AssignedAt IS NOT NULL AND
   AssignmentSource IS NOT NULL AND AssignmentSource IN ('School','Manual','Auto') AND
   AssignmentReason IS NOT NULL AND LEN(LTRIM(RTRIM(AssignmentReason)))>0 AND
   AssignmentReference IS NOT NULL AND LEN(LTRIM(RTRIM(AssignmentReference)))>0));
CREATE INDEX IX_GV03_Enrollment_Supervisor ON dbo.CourseEnrollments(SupervisorLecturerId,InternshipRoundId,ThesisRoundId,RegistrationStatus) WHERE SupervisorLecturerId IS NOT NULL;
GO
CREATE TABLE dbo.RoundLecturerQuotas (
 QuotaId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RoundLecturerQuotas PRIMARY KEY,
 InternshipRoundId int NULL,
 ThesisRoundId int NULL,
 DemoCourseReference nvarchar(200) NULL,
 DemoDepartmentId int NULL,
 LecturerId int NOT NULL,
 StudentLimit int NOT NULL,
 UpdatedByUserId int NOT NULL,
 UpdatedAt datetime2(7) NOT NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_GV03_Quota_Module CHECK (
  (InternshipRoundId IS NOT NULL AND ThesisRoundId IS NULL AND DemoCourseReference IS NULL AND DemoDepartmentId IS NULL) OR
  (InternshipRoundId IS NULL AND ThesisRoundId IS NOT NULL AND DemoCourseReference IS NULL AND DemoDepartmentId IS NULL) OR
  (InternshipRoundId IS NULL AND ThesisRoundId IS NULL AND DemoCourseReference IS NOT NULL AND LEN(LTRIM(RTRIM(DemoCourseReference)))>0 AND DemoDepartmentId IS NOT NULL)),
 CONSTRAINT CK_GV03_Quota_Limit CHECK (StudentLimit>=0),
 CONSTRAINT FK_GV03_Quota_Internship FOREIGN KEY(InternshipRoundId) REFERENCES dbo.InternshipRounds(InternshipRoundId),
 CONSTRAINT FK_GV03_Quota_Thesis FOREIGN KEY(ThesisRoundId) REFERENCES dbo.ThesisRounds(ThesisRoundId),
 CONSTRAINT FK_GV03_Quota_Lecturer FOREIGN KEY(LecturerId) REFERENCES dbo.Lecturers(LecturerId),
 CONSTRAINT FK_GV03_Quota_DemoDepartment FOREIGN KEY(DemoDepartmentId) REFERENCES dbo.Departments(DepartmentId),
 CONSTRAINT FK_GV03_Quota_Actor FOREIGN KEY(UpdatedByUserId) REFERENCES dbo.Users(UserId));
CREATE UNIQUE INDEX UX_GV03_Quota_Internship ON dbo.RoundLecturerQuotas(InternshipRoundId,LecturerId) WHERE InternshipRoundId IS NOT NULL;
CREATE UNIQUE INDEX UX_GV03_Quota_Thesis ON dbo.RoundLecturerQuotas(ThesisRoundId,LecturerId) WHERE ThesisRoundId IS NOT NULL;
CREATE UNIQUE INDEX UX_GV03_Quota_Demo ON dbo.RoundLecturerQuotas(DemoCourseReference,LecturerId) WHERE DemoCourseReference IS NOT NULL;
GO
CREATE TRIGGER dbo.TR_GV03_Quotas ON dbo.RoundLecturerQuotas AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @lock int;
 EXEC @lock=sys.sp_getapplock @Resource='GV03.Supervision',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @lock<0 THROW 51201,'GV03 allocation lock unavailable.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.QuotaId=i.QuotaId WHERE
  i.LecturerId<>d.LecturerId OR ISNULL(i.InternshipRoundId,0)<>ISNULL(d.InternshipRoundId,0) OR ISNULL(i.ThesisRoundId,0)<>ISNULL(d.ThesisRoundId,0) OR
  ISNULL(i.DemoCourseReference,'')<>ISNULL(d.DemoCourseReference,'') OR ISNULL(i.DemoDepartmentId,0)<>ISNULL(d.DemoDepartmentId,0))
  THROW 51202,'Quota identity and round are immutable.',1;
 IF EXISTS(SELECT 1 FROM inserted q JOIN dbo.Lecturers l ON l.LecturerId=q.LecturerId
  JOIN dbo.Users u ON u.UserId=l.LecturerId
  LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=q.InternshipRoundId
  LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=q.ThesisRoundId
  WHERE l.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId,q.DemoDepartmentId) OR u.IsActive=0 OR
   (q.DemoCourseReference IS NULL AND COALESCE(ir.Status,tr.Status) NOT IN ('Open','InProgress','Defense')) OR
   NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=l.LecturerId AND r.RoleCode='Lecturer') OR
   NOT EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.UserRoles ur ON ur.UserId=a.UserId JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE a.UserId=q.UpdatedByUserId AND a.IsActive=1 AND r.RoleCode='Admin'))
  THROW 51202,'Quota requires an active Lecturer in the round faculty and an active Admin.',1;
 IF EXISTS(SELECT 1 FROM dbo.CourseEnrollments e JOIN deleted d ON d.LecturerId=e.SupervisorLecturerId AND
   (d.InternshipRoundId=e.InternshipRoundId OR d.ThesisRoundId=e.ThesisRoundId)
  LEFT JOIN dbo.RoundLecturerQuotas q ON q.QuotaId=d.QuotaId
  WHERE e.RegistrationStatus='Enrolled' AND q.QuotaId IS NULL)
  THROW 51203,'A quota with assigned students cannot be removed or moved.',1;
 IF EXISTS(SELECT 1 FROM dbo.RoundLecturerQuotas q JOIN (SELECT SupervisorLecturerId,InternshipRoundId,ThesisRoundId,COUNT_BIG(*) n
   FROM dbo.CourseEnrollments WHERE SupervisorLecturerId IS NOT NULL AND RegistrationStatus='Enrolled'
   GROUP BY SupervisorLecturerId,InternshipRoundId,ThesisRoundId) e
   ON e.SupervisorLecturerId=q.LecturerId AND (q.InternshipRoundId=e.InternshipRoundId OR q.ThesisRoundId=e.ThesisRoundId)
   WHERE e.n>q.StudentLimit) THROW 51203,'Quota is below the existing student load.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV03_Assignments ON dbo.CourseEnrollments AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
  WHERE ISNULL(i.SupervisorLecturerId,0)<>ISNULL(d.SupervisorLecturerId,0) OR
   ISNULL(i.AssignmentSource,'')<>ISNULL(d.AssignmentSource,'') OR ISNULL(i.AssignmentReason,'')<>ISNULL(d.AssignmentReason,'') OR
   ISNULL(i.AssignmentReference,'')<>ISNULL(d.AssignmentReference,'') OR ISNULL(i.AssignedByUserId,0)<>ISNULL(d.AssignedByUserId,0) OR
   ISNULL(i.AssignedAt,'19000101')<>ISNULL(d.AssignedAt,'19000101')) RETURN;
 DECLARE @lock int;
 EXEC @lock=sys.sp_getapplock @Resource='GV03.Supervision',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @lock<0 THROW 51201,'GV03 allocation lock unavailable.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
  WHERE d.SupervisorLecturerId IS NOT NULL AND i.SupervisorLecturerId IS NULL)
  THROW 51204,'Official assignments require a reasoned replacement, not removal.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.Students s ON s.StudentId=i.StudentId
  JOIN dbo.Users u ON u.UserId=s.StudentId JOIN dbo.Classes c ON c.ClassId=s.ClassId JOIN dbo.Majors m ON m.MajorId=c.MajorId
  JOIN dbo.RoundTrainingScopes sc ON sc.ScopeId=i.ScopeId JOIN dbo.TrainingProgramVersions pv ON pv.ProgramVersionId=sc.ProgramVersionId
  JOIN dbo.TrainingCohorts co ON co.CohortId=pv.CohortId
  JOIN dbo.Lecturers l ON l.LecturerId=i.SupervisorLecturerId JOIN dbo.Users lu ON lu.UserId=l.LecturerId
  LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=i.InternshipRoundId LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=i.ThesisRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND
   (i.RegistrationStatus<>'Enrolled' OR s.Gpa IS NULL OR s.Gpa<2 OR s.Gpa>4 OR u.IsActive=0 OR lu.IsActive=0 OR
    s.TrainingProgramVersionId IS NULL OR s.TrainingProgramVersionId<>sc.ProgramVersionId OR c.CohortYear<>co.CohortCode OR
    pv.Status<>'Approved' OR co.IsActive=0 OR pv.MajorId<>c.MajorId OR
    l.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId) OR m.DepartmentId<>l.DepartmentId OR
    COALESCE(ir.Status,tr.Status) NOT IN ('Open','InProgress','Defense') OR i.AssignedAt>SYSUTCDATETIME() OR
    NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=s.StudentId AND r.RoleCode='Student') OR
    NOT EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=l.LecturerId AND r.RoleCode='Lecturer') OR
    NOT EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.UserRoles ur ON ur.UserId=a.UserId JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE a.UserId=i.AssignedByUserId AND a.IsActive=1 AND r.RoleCode='Admin') OR
    NOT EXISTS(SELECT 1 FROM dbo.RoundLecturerQuotas q WHERE q.LecturerId=i.SupervisorLecturerId AND (q.InternshipRoundId=i.InternshipRoundId OR q.ThesisRoundId=i.ThesisRoundId))))
  THROW 51205,'Assignment requires official enrollment, GPA, faculty, active roles, round and configured student quota.',1;
 IF EXISTS(SELECT 1 FROM dbo.RoundLecturerQuotas q JOIN (SELECT SupervisorLecturerId,InternshipRoundId,ThesisRoundId,COUNT_BIG(*) n
   FROM dbo.CourseEnrollments WHERE SupervisorLecturerId IS NOT NULL AND RegistrationStatus='Enrolled'
   GROUP BY SupervisorLecturerId,InternshipRoundId,ThesisRoundId) e
   ON e.SupervisorLecturerId=q.LecturerId AND (q.InternshipRoundId=e.InternshipRoundId OR q.ThesisRoundId=e.ThesisRoundId)
   WHERE e.n>q.StudentLimit) THROW 51206,'Student quota exceeded.',1;
 -- Preserve assessed/completed work. History is never silently reassigned.
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.ThesisGroupMembers m ON m.StudentId=i.StudentId AND m.ThesisRoundId=i.ThesisRoundId AND m.MemberStatus='Active'
  JOIN dbo.ThesisGroups g ON g.GroupId=m.GroupId WHERE i.SupervisorLecturerId=g.ReviewerLecturerId)
  THROW 51207,'Supervisor and reviewer must remain different.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.InternshipPlacements p ON p.StudentId=i.StudentId AND p.InternshipRoundId=i.InternshipRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(p.SupervisorLecturerId,0)<>i.SupervisorLecturerId AND
   (p.Status NOT IN ('Active','PendingApproval') OR p.FinalScore IS NOT NULL OR EXISTS(SELECT 1 FROM dbo.Evaluations v WHERE v.InternshipPlacementId=p.PlacementId)))
  THROW 51207,'Internship history prevents supervisor replacement.',1;
 IF EXISTS(SELECT 1 FROM dbo.ThesisGroups g JOIN dbo.ThesisGroupMembers gm ON gm.GroupId=g.GroupId AND gm.MemberStatus='Active'
  JOIN inserted i ON i.StudentId=gm.StudentId AND i.ThesisRoundId=g.ThesisRoundId WHERE i.SupervisorLecturerId IS NOT NULL AND
  ISNULL(g.SupervisorLecturerId,0)<>i.SupervisorLecturerId AND
   (g.Status NOT IN ('Forming','Registered','InProgress') OR EXISTS(SELECT 1 FROM dbo.Evaluations v WHERE v.ThesisGroupId=g.GroupId) OR
    EXISTS(SELECT 1 FROM dbo.ThesisSubmissions s WHERE s.GroupId=g.GroupId)))
  THROW 51207,'Thesis history prevents supervisor replacement.',1;
 IF EXISTS(SELECT gm.GroupId FROM dbo.ThesisGroupMembers gm JOIN dbo.ThesisGroups g ON g.GroupId=gm.GroupId
  LEFT JOIN dbo.CourseEnrollments e ON e.StudentId=gm.StudentId AND e.ThesisRoundId=g.ThesisRoundId AND e.RegistrationStatus='Enrolled'
  WHERE gm.MemberStatus='Active' AND EXISTS(SELECT 1 FROM inserted i JOIN dbo.ThesisGroupMembers m2 ON m2.StudentId=i.StudentId AND m2.ThesisRoundId=i.ThesisRoundId WHERE m2.GroupId=gm.GroupId AND i.SupervisorLecturerId IS NOT NULL)
  GROUP BY gm.GroupId HAVING COUNT(DISTINCT e.SupervisorLecturerId)>1 OR COUNT(e.SupervisorLecturerId)<>COUNT(*))
  THROW 51208,'All active thesis group members must have the same official supervisor.',1;
 UPDATE p SET SupervisorLecturerId=i.SupervisorLecturerId FROM dbo.InternshipPlacements p JOIN inserted i ON i.StudentId=p.StudentId AND i.InternshipRoundId=p.InternshipRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(p.SupervisorLecturerId,0)<>i.SupervisorLecturerId;
 UPDATE g SET SupervisorLecturerId=i.SupervisorLecturerId FROM dbo.ThesisGroups g JOIN dbo.ThesisGroupMembers m ON m.GroupId=g.GroupId AND m.MemberStatus='Active'
  JOIN inserted i ON i.StudentId=m.StudentId AND i.ThesisRoundId=g.ThesisRoundId
  WHERE i.SupervisorLecturerId IS NOT NULL AND ISNULL(g.SupervisorLecturerId,0)<>i.SupervisorLecturerId;
END;
GO
CREATE TRIGGER dbo.TR_GV03_PlacementSource ON dbo.InternshipPlacements AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 UPDATE p SET SupervisorLecturerId=e.SupervisorLecturerId FROM dbo.InternshipPlacements p JOIN inserted i ON i.PlacementId=p.PlacementId
  LEFT JOIN deleted d ON d.PlacementId=i.PlacementId JOIN dbo.CourseEnrollments e ON e.StudentId=p.StudentId AND e.InternshipRoundId=p.InternshipRoundId
  WHERE d.PlacementId IS NULL AND p.SupervisorLecturerId IS NULL AND e.SupervisorLecturerId IS NOT NULL;
 IF EXISTS(SELECT 1 FROM dbo.InternshipPlacements p JOIN inserted i ON i.PlacementId=p.PlacementId
  JOIN dbo.CourseEnrollments e ON e.StudentId=p.StudentId AND e.InternshipRoundId=p.InternshipRoundId
  WHERE e.SupervisorLecturerId IS NOT NULL AND ISNULL(p.SupervisorLecturerId,0)<>e.SupervisorLecturerId)
  THROW 51209,'Use GV03 to change the official supervisor.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV03_GroupSource ON dbo.ThesisGroups AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted g JOIN dbo.ThesisGroupMembers m ON m.GroupId=g.GroupId AND m.MemberStatus='Active'
  JOIN dbo.CourseEnrollments e ON e.StudentId=m.StudentId AND e.ThesisRoundId=g.ThesisRoundId
  WHERE e.SupervisorLecturerId IS NOT NULL AND ISNULL(g.SupervisorLecturerId,0)<>e.SupervisorLecturerId)
  THROW 51209,'Use GV03 to change the official supervisor.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV03_GroupMembers ON dbo.ThesisGroupMembers AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT gm.GroupId FROM dbo.ThesisGroupMembers gm JOIN dbo.ThesisGroups g ON g.GroupId=gm.GroupId
  LEFT JOIN dbo.CourseEnrollments e ON e.StudentId=gm.StudentId AND e.ThesisRoundId=g.ThesisRoundId AND e.RegistrationStatus='Enrolled'
  WHERE gm.MemberStatus='Active' AND EXISTS(SELECT 1 FROM inserted i WHERE i.GroupId=gm.GroupId)
  GROUP BY gm.GroupId HAVING COUNT(e.SupervisorLecturerId)>0 AND (COUNT(DISTINCT e.SupervisorLecturerId)>1 OR COUNT(e.SupervisorLecturerId)<>COUNT(*)))
  THROW 51208,'A thesis group cannot mix official supervisors or unassigned members.',1;
 UPDATE g SET SupervisorLecturerId=e.SupervisorLecturerId FROM dbo.ThesisGroups g
  JOIN dbo.ThesisGroupMembers m ON m.GroupId=g.GroupId AND m.MemberStatus='Active'
  JOIN dbo.CourseEnrollments e ON e.StudentId=m.StudentId AND e.ThesisRoundId=g.ThesisRoundId
  WHERE g.SupervisorLecturerId IS NULL AND e.SupervisorLecturerId IS NOT NULL AND EXISTS(SELECT 1 FROM inserted i WHERE i.GroupId=g.GroupId);
 IF EXISTS(SELECT 1 FROM dbo.ThesisGroups g JOIN dbo.ThesisGroupMembers m ON m.GroupId=g.GroupId AND m.MemberStatus='Active'
  JOIN dbo.CourseEnrollments e ON e.StudentId=m.StudentId AND e.ThesisRoundId=g.ThesisRoundId
  WHERE e.SupervisorLecturerId IS NOT NULL AND ISNULL(g.SupervisorLecturerId,0)<>e.SupervisorLecturerId AND EXISTS(SELECT 1 FROM inserted i WHERE i.GroupId=g.GroupId))
  THROW 51209,'Group supervisor conflicts with the official course list.',1;
END;
