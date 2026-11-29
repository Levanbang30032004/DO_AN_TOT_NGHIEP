-- Reviewed Database First GV-04. The deployment runner owns the transaction,
-- baseline fingerprint, backup, recovery rehearsal and full data comparison.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51300,'GV04 requires the protected deployment transaction.',1;
IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')
 THROW 51300,'Unapproved GV04 database.',1;
IF COL_LENGTH('dbo.Companies','EmployerUserId') IS NOT NULL THROW 51300,'GV04 already or partially installed.',1;
IF EXISTS(SELECT 1 FROM dbo.Companies WHERE CompanyId<=0) THROW 51300,'Reserved company key range is occupied.',1;
ALTER TABLE dbo.Companies ADD EmployerUserId int NULL,
 PartnershipStatus varchar(12) NOT NULL CONSTRAINT DF_GV04_PartnerStatus DEFAULT('None'),
 ContactEmail nvarchar(150) NULL,ContactPhone varchar(20) NULL;
ALTER TABLE dbo.InternshipPositions ADD AllocationEnabled bit NOT NULL CONSTRAINT DF_GV04_AllocationEnabled DEFAULT(0),
 TargetMajorId int NULL,RowVersion rowversion NOT NULL;
ALTER TABLE dbo.InternshipPlacements ADD PositionId int NULL,CourseEnrollmentId int NULL,
 PlacementSource varchar(16) NULL,AllocatedByUserId int NULL,AllocatedAt datetime2(7) NULL,
 AllocationReason nvarchar(500) NULL,EmployerDecision varchar(12) NULL,
 EmployerDecisionByUserId int NULL,EmployerDecisionAt datetime2(7) NULL,EmployerDecisionReason nvarchar(500) NULL,
 RowVersion rowversion NOT NULL;
GO
-- Existing CompanyIds and every previous business column remain unchanged.
UPDATE dbo.Companies SET EmployerUserId=CompanyId;
DECLARE @fk sysname=(SELECT f.name FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON k.constraint_object_id=f.object_id
 WHERE f.parent_object_id=OBJECT_ID('dbo.Companies') AND f.referenced_object_id=OBJECT_ID('dbo.Users')
 AND COL_NAME(k.parent_object_id,k.parent_column_id)='CompanyId');
IF @fk IS NULL THROW 51300,'Expected original shared company/account FK.',1;
DECLARE @ddl nvarchar(max)='ALTER TABLE dbo.Companies DROP CONSTRAINT '+QUOTENAME(@fk);
EXEC sys.sp_executesql @ddl;
CREATE SEQUENCE dbo.GV04_CompanyKey AS int START WITH -1 INCREMENT BY -1 MINVALUE -2147483648 MAXVALUE -1 NO CYCLE NO CACHE;
ALTER TABLE dbo.Companies ADD CONSTRAINT DF_GV04_CompanyKey DEFAULT(NEXT VALUE FOR dbo.GV04_CompanyKey) FOR CompanyId,
 CONSTRAINT FK_GV04_Company_Employer FOREIGN KEY(EmployerUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV04_Partnership CHECK(PartnershipStatus IN ('None','Active','Suspended'));
CREATE UNIQUE INDEX UX_GV04_Company_Employer ON dbo.Companies(EmployerUserId) WHERE EmployerUserId IS NOT NULL;
ALTER TABLE dbo.InternshipPositions ADD CONSTRAINT FK_GV04_Position_Major FOREIGN KEY(TargetMajorId) REFERENCES dbo.Majors(MajorId);
ALTER TABLE dbo.InternshipPlacements ADD
 CONSTRAINT FK_GV04_Placement_Position FOREIGN KEY(PositionId) REFERENCES dbo.InternshipPositions(PositionId),
 CONSTRAINT FK_GV04_Placement_Enrollment FOREIGN KEY(CourseEnrollmentId) REFERENCES dbo.CourseEnrollments(EnrollmentId),
 CONSTRAINT FK_GV04_Placement_Allocator FOREIGN KEY(AllocatedByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT FK_GV04_Placement_Decider FOREIGN KEY(EmployerDecisionByUserId) REFERENCES dbo.Users(UserId),
 CONSTRAINT CK_GV04_Placement_Source CHECK(PlacementSource IS NULL OR PlacementSource IN ('Application','School')),
 CONSTRAINT CK_GV04_Placement_Decision CHECK(EmployerDecision IS NULL OR EmployerDecision IN ('Pending','Accepted','Rejected','Cancelled')),
 CONSTRAINT CK_GV04_School_Allocation CHECK(PlacementSource IS NULL OR PlacementSource<>'School' OR
  (PositionId IS NOT NULL AND CourseEnrollmentId IS NOT NULL AND CompanyId IS NOT NULL AND ApplicationId IS NULL AND
   AllocatedByUserId IS NOT NULL AND AllocatedAt IS NOT NULL AND AllocationReason IS NOT NULL AND LEN(LTRIM(RTRIM(AllocationReason)))>=3 AND
   EmployerDecision IS NOT NULL AND
   ((EmployerDecision='Pending' AND Status='PendingApproval' AND EmployerDecisionByUserId IS NULL AND EmployerDecisionAt IS NULL AND EmployerDecisionReason IS NULL) OR
    (EmployerDecision='Accepted' AND Status IN ('Active','Completed') AND EmployerDecisionByUserId IS NOT NULL AND EmployerDecisionAt IS NOT NULL) OR
    (EmployerDecision IN ('Rejected','Cancelled') AND Status='Dropped' AND EmployerDecisionByUserId IS NOT NULL AND EmployerDecisionAt IS NOT NULL AND EmployerDecisionReason IS NOT NULL AND LEN(LTRIM(RTRIM(EmployerDecisionReason)))>=3))));
DECLARE @uq sysname=(SELECT i.name FROM sys.indexes i WHERE i.object_id=OBJECT_ID('dbo.InternshipPlacements') AND i.is_unique=1 AND i.has_filter=0
 AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0)=2
 AND EXISTS(SELECT 1 FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND c.name='StudentId')
 AND EXISTS(SELECT 1 FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND c.name='InternshipRoundId'));
IF @uq IS NULL THROW 51300,'Expected original unique student/round constraint.',1;
IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID('dbo.InternshipPlacements') AND name=@uq)
 SET @ddl='ALTER TABLE dbo.InternshipPlacements DROP CONSTRAINT '+QUOTENAME(@uq);
ELSE SET @ddl='DROP INDEX '+QUOTENAME(@uq)+' ON dbo.InternshipPlacements';
EXEC sys.sp_executesql @ddl;
CREATE UNIQUE INDEX UX_GV04_Placement_Effective ON dbo.InternshipPlacements(InternshipRoundId,StudentId) WHERE Status<>'Dropped';
CREATE INDEX IX_GV04_Placement_Position ON dbo.InternshipPlacements(PositionId,Status);
GO
CREATE TRIGGER dbo.TR_GV04_PositionCapacity ON dbo.InternshipPositions AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @lock int;EXEC @lock=sys.sp_getapplock @Resource='GV04.Capacity',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @lock<0 THROW 51301,'Capacity lock unavailable.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.Majors m ON m.MajorId=i.TargetMajorId JOIN dbo.InternshipRounds r ON r.InternshipRoundId=i.InternshipRoundId WHERE m.DepartmentId<>r.DepartmentId)
  THROW 51302,'Position target major and round faculty must match.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.PositionId=i.PositionId WHERE (i.CompanyId<>d.CompanyId OR i.InternshipRoundId<>d.InternshipRoundId) AND
  (EXISTS(SELECT 1 FROM dbo.InternshipApplications a WHERE a.PositionId=i.PositionId) OR EXISTS(SELECT 1 FROM dbo.InternshipPlacements p WHERE p.PositionId=i.PositionId)))
  THROW 51302,'Position company and round with history are immutable.',1;
 IF EXISTS(SELECT 1 FROM inserted i WHERE i.Quota<(SELECT COUNT_BIG(*) FROM dbo.InternshipPlacements p LEFT JOIN dbo.InternshipApplications a ON a.ApplicationId=p.ApplicationId
   WHERE COALESCE(p.PositionId,a.PositionId)=i.PositionId AND p.Status<>'Dropped')) THROW 51303,'Quota cannot fall below used or held seats.',1;
END;
GO
CREATE TRIGGER dbo.TR_GV04_PlacementIntegrity ON dbo.InternshipPlacements AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @lock int;EXEC @lock=sys.sp_getapplock @Resource='GV04.Capacity',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
 IF @lock<0 THROW 51301,'Capacity lock unavailable.',1;
 IF EXISTS(SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.PlacementId=d.PlacementId WHERE i.PlacementId IS NULL)
  THROW 51304,'Placement history cannot be deleted.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.PlacementId=i.PlacementId WHERE
  EXISTS(SELECT i.StudentId,i.InternshipRoundId,i.CompanyId,i.PositionId,i.CourseEnrollmentId,i.ApplicationId,i.PlacementSource,i.AllocatedByUserId,i.AllocatedAt,i.AllocationReason
   EXCEPT SELECT d.StudentId,d.InternshipRoundId,d.CompanyId,d.PositionId,d.CourseEnrollmentId,d.ApplicationId,d.PlacementSource,d.AllocatedByUserId,d.AllocatedAt,d.AllocationReason))
  THROW 51304,'Placement identity and allocation source are immutable; cancel with reason and create a new allocation.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.PlacementId=i.PlacementId WHERE
  (d.Status IN ('Dropped','Completed') AND i.Status<>d.Status) OR (i.Status='Dropped' AND d.Status<>'Dropped' AND
   (d.FinalScore IS NOT NULL OR EXISTS(SELECT 1 FROM dbo.Evaluations e WHERE e.InternshipPlacementId=d.PlacementId) OR
    EXISTS(SELECT 1 FROM dbo.InternshipDiaries x WHERE x.PlacementId=d.PlacementId) OR EXISTS(SELECT 1 FROM dbo.InternshipReports x WHERE x.PlacementId=d.PlacementId))))
  THROW 51305,'Completed, dropped or assessed placement history cannot be reassigned.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.InternshipPositions p ON p.PositionId=i.PositionId
  WHERE p.CompanyId<>i.CompanyId OR p.InternshipRoundId<>i.InternshipRoundId)
  THROW 51306,'Placement position, company and round must match.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.InternshipApplications a ON a.ApplicationId=i.ApplicationId JOIN dbo.InternshipPositions p ON p.PositionId=a.PositionId
  WHERE a.StudentId<>i.StudentId OR p.CompanyId<>i.CompanyId OR p.InternshipRoundId<>i.InternshipRoundId OR (i.PositionId IS NOT NULL AND i.PositionId<>a.PositionId))
  THROW 51306,'Application source does not match the placement.',1;
 IF EXISTS(SELECT 1 FROM inserted i LEFT JOIN dbo.CourseEnrollments e ON e.EnrollmentId=i.CourseEnrollmentId
  WHERE i.CourseEnrollmentId IS NOT NULL AND (e.StudentId<>i.StudentId OR e.InternshipRoundId<>i.InternshipRoundId OR e.InternshipRoundId IS NULL))
  THROW 51306,'Enrollment source does not match the placement.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.PlacementId=i.PlacementId WHERE d.PlacementSource='School' AND
  (d.EmployerDecision IN ('Rejected','Cancelled') AND EXISTS(SELECT i.EmployerDecision,i.EmployerDecisionByUserId,i.EmployerDecisionAt,i.EmployerDecisionReason EXCEPT SELECT d.EmployerDecision,d.EmployerDecisionByUserId,d.EmployerDecisionAt,d.EmployerDecisionReason)))
  THROW 51304,'Rejection and cancellation decisions are immutable.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.InternshipPositions p ON p.PositionId=i.PositionId JOIN dbo.Companies c ON c.CompanyId=p.CompanyId
  JOIN dbo.InternshipRounds r ON r.InternshipRoundId=i.InternshipRoundId JOIN dbo.Students s ON s.StudentId=i.StudentId
  JOIN dbo.Users u ON u.UserId=s.StudentId JOIN dbo.Classes cl ON cl.ClassId=s.ClassId JOIN dbo.Majors m ON m.MajorId=cl.MajorId
  JOIN dbo.CourseEnrollments e ON e.EnrollmentId=i.CourseEnrollmentId JOIN dbo.RoundTrainingScopes sc ON sc.ScopeId=e.ScopeId
  JOIN dbo.TrainingProgramVersions pv ON pv.ProgramVersionId=sc.ProgramVersionId JOIN dbo.TrainingCohorts co ON co.CohortId=pv.CohortId
  LEFT JOIN dbo.Users owner ON owner.UserId=c.EmployerUserId LEFT JOIN dbo.Lecturers l ON l.LecturerId=e.SupervisorLecturerId LEFT JOIN dbo.Users lu ON lu.UserId=l.LecturerId
  LEFT JOIN deleted previous ON previous.PlacementId=i.PlacementId
  WHERE i.PlacementSource='School' AND i.Status IN ('PendingApproval','Active') AND
  (previous.PlacementId IS NULL OR previous.Status<>i.Status OR EXISTS(SELECT i.SupervisorLecturerId EXCEPT SELECT previous.SupervisorLecturerId)) AND
  (e.RegistrationStatus<>'Enrolled' OR s.Gpa IS NULL OR s.Gpa<2 OR s.Gpa>4 OR u.IsActive=0 OR e.SupervisorLecturerId IS NULL OR i.SupervisorLecturerId IS NULL OR i.SupervisorLecturerId<>e.SupervisorLecturerId OR
   s.TrainingProgramVersionId IS NULL OR s.TrainingProgramVersionId<>pv.ProgramVersionId OR pv.Status<>'Approved' OR co.IsActive=0 OR pv.MajorId<>cl.MajorId OR m.DepartmentId<>r.DepartmentId OR l.DepartmentId<>r.DepartmentId OR lu.IsActive=0 OR
   p.AllocationEnabled=0 OR p.ApprovalStatus<>'Approved' OR c.PartnershipStatus<>'Active' OR c.VerificationStatus<>'Approved' OR owner.UserId IS NULL OR owner.IsActive=0 OR
   (p.TargetMajorId IS NOT NULL AND p.TargetMajorId<>cl.MajorId) OR r.Status NOT IN ('Open','InProgress') OR CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME()))>r.InternshipEnd OR i.AllocatedAt>SYSUTCDATETIME() OR
   NOT EXISTS(SELECT 1 FROM dbo.UserRoles x JOIN dbo.Roles z ON z.RoleId=x.RoleId WHERE x.UserId=u.UserId AND z.RoleCode='Student') OR
   NOT EXISTS(SELECT 1 FROM dbo.UserRoles x JOIN dbo.Roles z ON z.RoleId=x.RoleId WHERE x.UserId=owner.UserId AND z.RoleCode='Employer') OR
   NOT EXISTS(SELECT 1 FROM dbo.UserRoles x JOIN dbo.Roles z ON z.RoleId=x.RoleId WHERE x.UserId=l.LecturerId AND z.RoleCode='Lecturer') OR
   NOT EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.UserRoles x ON x.UserId=a.UserId JOIN dbo.Roles z ON z.RoleId=x.RoleId WHERE a.UserId=i.AllocatedByUserId AND a.IsActive=1 AND z.RoleCode='Admin')))
  THROW 51307,'School allocation requires official enrollment/supervision, GPA, active roles, approved partner/position and matching scope.',1;
 IF EXISTS(SELECT 1 FROM inserted i JOIN dbo.Companies c ON c.CompanyId=i.CompanyId WHERE i.PlacementSource='School' AND
  ((i.EmployerDecision IN ('Accepted','Rejected') AND (i.EmployerDecisionByUserId<>c.EmployerUserId OR c.EmployerUserId IS NULL)) OR
   (i.EmployerDecision='Cancelled' AND NOT EXISTS(SELECT 1 FROM dbo.Users a JOIN dbo.UserRoles x ON x.UserId=a.UserId JOIN dbo.Roles r ON r.RoleId=x.RoleId WHERE a.UserId=i.EmployerDecisionByUserId AND a.IsActive=1 AND r.RoleCode='Admin')) OR
   i.EmployerDecisionAt>SYSUTCDATETIME())) THROW 51308,'Decision actor or time is invalid.',1;
 IF EXISTS(SELECT 1 FROM dbo.InternshipPositions pos WHERE pos.Quota<(SELECT COUNT_BIG(*) FROM dbo.InternshipPlacements p LEFT JOIN dbo.InternshipApplications a ON a.ApplicationId=p.ApplicationId WHERE COALESCE(p.PositionId,a.PositionId)=pos.PositionId AND p.Status<>'Dropped'))
  THROW 51303,'Position capacity exceeded across recruitment and school allocation.',1;
END;
