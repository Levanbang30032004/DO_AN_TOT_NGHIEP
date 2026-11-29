-- APPROVED DESIGN; deployment requires separate owner approval and maintenance/backup plan.
-- Prepared deployment artifact. Tested on the named synthetic database only. NEVER applied to main by this task.
-- Main requires BOTH opt-ins, a verified backup and explicit deployment approval. Design approval alone is insufficient.
-- Ten guarded tables need reviewed EF SQL Server OUTPUT compatibility before writers resume.
-- See docs/stage3-design.md; no current entity/DbContext changes are authorized by this file.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @ApplyReviewedDraft bit = 0;
IF @ApplyReviewedDraft = 0
BEGIN
    PRINT N'DRAFT ONLY: review design, authorize a separate SQL test database, validate there first.';
    RETURN;
END;
DECLARE @AllowMainDeployment bit = 0;
IF (DB_NAME() = N'DO_AN_TOT_NGHIEP' AND @AllowMainDeployment <> 1) OR
   (DB_NAME() <> N'DO_AN_TOT_NGHIEP' AND DB_NAME() NOT LIKE N'DO[_]AN[_]STAGE1[_]TEST[_]%')
    THROW 51100, 'Explicit deployment authorization or a separately authorized named test database is required.', 1;
IF OBJECT_ID(N'dbo.Students', N'U') IS NULL OR OBJECT_ID(N'dbo.Classes', N'U') IS NULL OR
   OBJECT_ID(N'dbo.Majors', N'U') IS NULL OR OBJECT_ID(N'dbo.Departments', N'U') IS NULL OR
   OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL OR
   OBJECT_ID(N'dbo.InternshipRounds', N'U') IS NULL OR OBJECT_ID(N'dbo.ThesisRounds', N'U') IS NULL
    THROW 51101, 'The reviewed existing schema is required; this script never initializes a database.', 1;
-- Full baseline: columns, identities, precision, nulls, computed/defaults, keys, FK actions, checks, indexes and triggers.
DECLARE @Stage3BaselineOnly bit=0;
DECLARE @schema nvarchar(max)=CONCAT(
 CONVERT(nvarchar(max),(SELECT s.name AS [schema],t.name AS [table],c.name,c.column_id,c.is_nullable,c.is_identity,c.is_computed,
     ty.name AS [type],c.max_length,c.precision,c.scale,c.collation_name,
     REPLACE(cc.definition,CHAR(13),'') AS computed_definition,REPLACE(dc.definition,CHAR(13),'') AS default_definition,
     cc.is_persisted,CONVERT(nvarchar(100),ic.seed_value) AS seed_value,CONVERT(nvarchar(100),ic.increment_value) AS increment_value
  FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id
  JOIN sys.types ty ON ty.user_type_id=c.user_type_id
  LEFT JOIN sys.computed_columns cc ON cc.object_id=c.object_id AND cc.column_id=c.column_id
  LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id
  LEFT JOIN sys.identity_columns ic ON ic.object_id=c.object_id AND ic.column_id=c.column_id
  WHERE t.is_ms_shipped=0 AND (@Stage3BaselineOnly=0 OR (t.name NOT IN ('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments') AND NOT(t.name='Students' AND c.name='TrainingProgramVersionId'))) ORDER BY s.name,t.name,c.column_id FOR XML PATH('column'),TYPE)),
 CONVERT(nvarchar(max),(SELECT t.name,i.type,i.is_unique,i.is_primary_key,i.is_unique_constraint,REPLACE(i.filter_definition,CHAR(13),'') AS filter_definition,i.is_disabled,
     (SELECT c.name,ic.key_ordinal,ic.is_descending_key,ic.is_included_column FROM sys.index_columns ic
       JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
       WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id ORDER BY ic.index_column_id FOR XML PATH('key'),TYPE) AS keys
  FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id
  WHERE t.is_ms_shipped=0 AND i.index_id>0 AND (@Stage3BaselineOnly=0 OR (t.name NOT IN ('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments') AND i.name<>'IX_Students_TrainingProgram'))
  ORDER BY t.name,i.is_primary_key DESC,i.type,i.is_unique,i.filter_definition,
    (SELECT c.name+',' FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
     WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id ORDER BY ic.index_column_id FOR XML PATH(''))
  FOR XML PATH('index'),TYPE)),
 CONVERT(nvarchar(max),(SELECT OBJECT_NAME(f.parent_object_id) AS parent_table,OBJECT_NAME(f.referenced_object_id) AS referenced_table,
      f.delete_referential_action,f.update_referential_action,f.is_disabled,f.is_not_trusted,
     (SELECT pc.name AS parent_column,rc.name AS referenced_column FROM sys.foreign_key_columns fc
      JOIN sys.columns pc ON pc.object_id=fc.parent_object_id AND pc.column_id=fc.parent_column_id
      JOIN sys.columns rc ON rc.object_id=fc.referenced_object_id AND rc.column_id=fc.referenced_column_id
      WHERE fc.constraint_object_id=f.object_id ORDER BY fc.constraint_column_id FOR XML PATH('fkcolumn'),TYPE) AS columns
  FROM sys.foreign_keys f WHERE @Stage3BaselineOnly=0 OR (OBJECT_NAME(f.parent_object_id) NOT IN ('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments') AND f.name<>'FK_Students_TrainingProgram') ORDER BY parent_table,referenced_table,
     (SELECT pc.name+',' FROM sys.foreign_key_columns fc JOIN sys.columns pc ON pc.object_id=fc.parent_object_id AND pc.column_id=fc.parent_column_id
      WHERE fc.constraint_object_id=f.object_id ORDER BY fc.constraint_column_id FOR XML PATH(''))
  FOR XML PATH('foreignkey'),TYPE)),
 CONVERT(nvarchar(max),(SELECT OBJECT_NAME(parent_object_id) AS [table],REPLACE(definition,CHAR(13),'') AS definition,is_disabled,is_not_trusted
  FROM sys.check_constraints WHERE @Stage3BaselineOnly=0 OR OBJECT_NAME(parent_object_id) NOT IN ('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments') ORDER BY [table],definition FOR XML PATH('check'),TYPE)),
 CONVERT(nvarchar(max),(SELECT OBJECT_NAME(parent_id) AS [table],name,is_disabled,REPLACE(OBJECT_DEFINITION(object_id),CHAR(13),'') AS definition
  FROM sys.triggers WHERE parent_class=1 AND (@Stage3BaselineOnly=0 OR name NOT LIKE 'TR[_]Stage3[_]%') ORDER BY [table],name FOR XML PATH('trigger'),TYPE)));
-- Owner-approved 29/11 compatibility: retain sysdiagrams and Companies.VerifiedByUserId column_id=12.
-- Both entries cover ALL canonical metadata. Any third state still fails before DDL.
IF CONVERT(varchar(64),HASHBYTES('SHA2_256',@schema),2) NOT IN (
    '0945C7C971EDB32BAB7F2146D8BF38F57D417824E83B022871DF495E3F331ACF',
    '63745FD2DB82B684B66C7EF71CBF06505B6E113BEF483119B833C022ADBF6B11')
    THROW 51103, 'Full 30-table baseline metadata mismatch; no schema changes applied.', 1;

IF OBJECT_ID(N'dbo.TrainingCohorts', N'U') IS NOT NULL OR OBJECT_ID(N'dbo.TrainingProgramVersions', N'U') IS NOT NULL OR
   OBJECT_ID(N'dbo.RoundTrainingScopes', N'U') IS NOT NULL OR OBJECT_ID(N'dbo.CourseEnrollmentBatches', N'U') IS NOT NULL OR
   OBJECT_ID(N'dbo.CourseEnrollments', N'U') IS NOT NULL OR COL_LENGTH(N'dbo.Students', N'TrainingProgramVersionId') IS NOT NULL
    THROW 51102, 'Already applied or conflicting objects: no automatic replacement or partial retry.', 1;
BEGIN TRY
    BEGIN TRANSACTION;
CREATE TABLE dbo.TrainingCohorts (
    CohortId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingCohorts PRIMARY KEY,
    CohortCode varchar(20) NOT NULL CONSTRAINT UQ_TrainingCohorts_Code UNIQUE,
    CohortName nvarchar(100) NOT NULL,
    IsActive bit NOT NULL CONSTRAINT DF_TrainingCohorts_Active DEFAULT (1),
    CreatedByUserId int NOT NULL CONSTRAINT FK_TrainingCohorts_Creator REFERENCES dbo.Users(UserId),
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_TrainingCohorts_Created DEFAULT SYSUTCDATETIME(),
    RowVersion rowversion NOT NULL,
    CONSTRAINT CK_TrainingCohorts_Text CHECK (LEN(LTRIM(RTRIM(CohortCode))) > 0 AND LEN(LTRIM(RTRIM(CohortName))) > 0)
);
CREATE TABLE dbo.TrainingProgramVersions (
    ProgramVersionId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingProgramVersions PRIMARY KEY,
    CohortId int NOT NULL CONSTRAINT FK_TrainingProgramVersions_Cohort REFERENCES dbo.TrainingCohorts(CohortId),
    MajorId int NOT NULL CONSTRAINT FK_TrainingProgramVersions_Major REFERENCES dbo.Majors(MajorId),
    ProgramCode varchar(30) NOT NULL,
    ProgramName nvarchar(200) NOT NULL,
    VersionNumber int NOT NULL,
    InternshipCredits decimal(5,2) NULL,
    ThesisCredits decimal(5,2) NULL,
    TotalCredits AS CONVERT(decimal(6,2), InternshipCredits + ThesisCredits) PERSISTED,
    Status varchar(12) NOT NULL,
    SourceReference nvarchar(300) NULL,
    CreatedByUserId int NOT NULL CONSTRAINT FK_TrainingProgramVersions_Creator REFERENCES dbo.Users(UserId),
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_TrainingProgramVersions_Created DEFAULT SYSUTCDATETIME(),
    ApprovedByUserId int NULL CONSTRAINT FK_TrainingProgramVersions_Approver REFERENCES dbo.Users(UserId),
    ApprovedAt datetime2(7) NULL,
    RowVersion rowversion NOT NULL,
    CONSTRAINT UQ_TrainingProgramVersions_Identity UNIQUE (CohortId, MajorId, ProgramCode, VersionNumber),
    CONSTRAINT CK_TrainingProgramVersions_Version CHECK (VersionNumber > 0),
    CONSTRAINT CK_TrainingProgramVersions_Text CHECK (LEN(LTRIM(RTRIM(ProgramCode))) > 0 AND LEN(LTRIM(RTRIM(ProgramName))) > 0),
    CONSTRAINT CK_TrainingProgramVersions_Credits CHECK ((InternshipCredits IS NULL OR InternshipCredits > 0) AND (ThesisCredits IS NULL OR ThesisCredits > 0)),
    CONSTRAINT CK_TrainingProgramVersions_Approval CHECK (
        (Status = 'Draft' AND ApprovedByUserId IS NULL AND ApprovedAt IS NULL) OR
        (Status IN ('Approved','Retired') AND InternshipCredits IS NOT NULL AND ThesisCredits IS NOT NULL AND
         ApprovedByUserId IS NOT NULL AND ApprovedAt IS NOT NULL AND SourceReference IS NOT NULL AND LEN(LTRIM(RTRIM(SourceReference))) > 0))
);
CREATE TABLE dbo.RoundTrainingScopes (
    ScopeId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RoundTrainingScopes PRIMARY KEY,
    ProgramVersionId int NOT NULL CONSTRAINT FK_RoundTrainingScopes_Program REFERENCES dbo.TrainingProgramVersions(ProgramVersionId),
    InternshipRoundId int NULL CONSTRAINT FK_RoundTrainingScopes_Internship REFERENCES dbo.InternshipRounds(InternshipRoundId),
    ThesisRoundId int NULL CONSTRAINT FK_RoundTrainingScopes_Thesis REFERENCES dbo.ThesisRounds(ThesisRoundId),
    SourceReference nvarchar(300) NOT NULL,
    ApprovedByUserId int NOT NULL CONSTRAINT FK_RoundTrainingScopes_Approver REFERENCES dbo.Users(UserId),
    ApprovedAt datetime2(7) NOT NULL,
    RowVersion rowversion NOT NULL,
    CONSTRAINT UQ_RoundTrainingScopes_InternshipKey UNIQUE (ScopeId, InternshipRoundId),
    CONSTRAINT UQ_RoundTrainingScopes_ThesisKey UNIQUE (ScopeId, ThesisRoundId),
    CONSTRAINT CK_RoundTrainingScopes_Module CHECK ((InternshipRoundId IS NOT NULL AND ThesisRoundId IS NULL) OR (InternshipRoundId IS NULL AND ThesisRoundId IS NOT NULL)),
    CONSTRAINT CK_RoundTrainingScopes_Source CHECK (LEN(LTRIM(RTRIM(SourceReference))) > 0)
);
CREATE UNIQUE INDEX UX_RoundTrainingScopes_Internship ON dbo.RoundTrainingScopes(InternshipRoundId, ProgramVersionId) WHERE InternshipRoundId IS NOT NULL;
CREATE UNIQUE INDEX UX_RoundTrainingScopes_Thesis ON dbo.RoundTrainingScopes(ThesisRoundId, ProgramVersionId) WHERE ThesisRoundId IS NOT NULL;
CREATE TABLE dbo.CourseEnrollmentBatches (
    BatchId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseEnrollmentBatches PRIMARY KEY,
    CreationTransactionId bigint NOT NULL CONSTRAINT DF_CourseEnrollmentBatches_Transaction DEFAULT CURRENT_TRANSACTION_ID(),
    ScopeId int NOT NULL CONSTRAINT FK_CourseEnrollmentBatches_Scope REFERENCES dbo.RoundTrainingScopes(ScopeId),
    InputKind varchar(10) NOT NULL,
    SourceReference nvarchar(300) NOT NULL,
    SourceHash varbinary(32) NOT NULL,
    ConfirmationKey uniqueidentifier NOT NULL CONSTRAINT UQ_CourseEnrollmentBatches_Confirmation UNIQUE,
    ReferenceFingerprint varbinary(32) NOT NULL,
    ReceivedByUserId int NOT NULL CONSTRAINT FK_CourseEnrollmentBatches_Receiver REFERENCES dbo.Users(UserId),
    ReceivedAt datetime2(7) NOT NULL,
    ConfirmedByUserId int NOT NULL CONSTRAINT FK_CourseEnrollmentBatches_Confirmer REFERENCES dbo.Users(UserId),
    ConfirmedAt datetime2(7) NOT NULL,
    CONSTRAINT UQ_CourseEnrollmentBatches_ScopeKey UNIQUE (BatchId, ScopeId),
    CONSTRAINT UQ_CourseEnrollmentBatches_Source UNIQUE (ScopeId, SourceHash),
    CONSTRAINT CK_CourseEnrollmentBatches_Input CHECK (InputKind IN ('Excel','Manual')),
    CONSTRAINT CK_CourseEnrollmentBatches_Source CHECK (LEN(LTRIM(RTRIM(SourceReference))) > 0 AND DATALENGTH(SourceHash)=32 AND DATALENGTH(ReferenceFingerprint)=32),
    CONSTRAINT CK_CourseEnrollmentBatches_Time CHECK (ConfirmedAt >= ReceivedAt)
);
CREATE TABLE dbo.CourseEnrollments (
    EnrollmentId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseEnrollments PRIMARY KEY,
    StudentId int NOT NULL CONSTRAINT FK_CourseEnrollments_Student REFERENCES dbo.Students(StudentId),
    ScopeId int NOT NULL,
    BatchId int NOT NULL,
    InternshipRoundId int NULL CONSTRAINT FK_CourseEnrollments_Internship REFERENCES dbo.InternshipRounds(InternshipRoundId),
    ThesisRoundId int NULL CONSTRAINT FK_CourseEnrollments_Thesis REFERENCES dbo.ThesisRounds(ThesisRoundId),
    RegistrationStatus varchar(12) NOT NULL,
    RowVersion rowversion NOT NULL,
    CONSTRAINT FK_CourseEnrollments_BatchScope FOREIGN KEY (BatchId, ScopeId) REFERENCES dbo.CourseEnrollmentBatches(BatchId, ScopeId),
    CONSTRAINT FK_CourseEnrollments_InternshipScope FOREIGN KEY (ScopeId, InternshipRoundId) REFERENCES dbo.RoundTrainingScopes(ScopeId, InternshipRoundId),
    CONSTRAINT FK_CourseEnrollments_ThesisScope FOREIGN KEY (ScopeId, ThesisRoundId) REFERENCES dbo.RoundTrainingScopes(ScopeId, ThesisRoundId),
    CONSTRAINT CK_CourseEnrollments_Module CHECK ((InternshipRoundId IS NOT NULL AND ThesisRoundId IS NULL) OR (InternshipRoundId IS NULL AND ThesisRoundId IS NOT NULL)),
    CONSTRAINT CK_CourseEnrollments_Status CHECK (RegistrationStatus IN ('Enrolled','Withdrawn'))
);
CREATE UNIQUE INDEX UX_CourseEnrollments_StudentInternship ON dbo.CourseEnrollments(StudentId, InternshipRoundId) WHERE InternshipRoundId IS NOT NULL;
CREATE UNIQUE INDEX UX_CourseEnrollments_StudentThesis ON dbo.CourseEnrollments(StudentId, ThesisRoundId) WHERE ThesisRoundId IS NOT NULL;
CREATE INDEX IX_CourseEnrollments_Batch ON dbo.CourseEnrollments(BatchId, EnrollmentId);
CREATE INDEX IX_CourseEnrollments_ScopeStatus ON dbo.CourseEnrollments(ScopeId, RegistrationStatus, StudentId);
CREATE INDEX IX_CourseEnrollmentBatches_ScopeTime ON dbo.CourseEnrollmentBatches(ScopeId, ConfirmedAt, BatchId);
EXEC(N'ALTER TABLE dbo.Students ADD TrainingProgramVersionId int NULL;');
EXEC(N'ALTER TABLE dbo.Students ADD CONSTRAINT FK_Students_TrainingProgram FOREIGN KEY (TrainingProgramVersionId) REFERENCES dbo.TrainingProgramVersions(ProgramVersionId);');
EXEC(N'CREATE INDEX IX_Students_TrainingProgram ON dbo.Students(TrainingProgramVersionId) WHERE TrainingProgramVersionId IS NOT NULL;');

-- Small set-based guards avoid duplicating cohort/major/department fields on scopes.
-- TR_Stage3_CohortHistory
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_CohortHistory ON dbo.TrainingCohorts AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.CohortId=i.CohortId WHERE i.CohortCode<>d.CohortCode AND EXISTS (SELECT 1 FROM dbo.TrainingProgramVersions p WHERE p.CohortId=i.CohortId))
        THROW 51124, ''A referenced cohort code is immutable; changing labels must not change cohort identity.'', 1;
END;');
-- TR_Stage3_ProgramHistory
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_ProgramHistory ON dbo.TrainingProgramVersions AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.ProgramVersionId=d.ProgramVersionId
        WHERE d.Status <> ''Draft'' AND (i.ProgramVersionId IS NULL OR i.Status=''Draft'' OR
        EXISTS (SELECT d.CohortId,d.MajorId,d.ProgramCode,d.ProgramName,d.VersionNumber,d.InternshipCredits,d.ThesisCredits,d.SourceReference,d.ApprovedByUserId,d.ApprovedAt,d.CreatedByUserId,d.CreatedAt
                EXCEPT SELECT i.CohortId,i.MajorId,i.ProgramCode,i.ProgramName,i.VersionNumber,i.InternshipCredits,i.ThesisCredits,i.SourceReference,i.ApprovedByUserId,i.ApprovedAt,i.CreatedByUserId,i.CreatedAt)))
        THROW 51110, ''Approved program content is immutable; create another version.'', 1;
    IF EXISTS (SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.ProgramVersionId=i.ProgramVersionId WHERE (d.ProgramVersionId IS NULL AND i.Status<>''Draft'') OR (d.Status=''Draft'' AND i.Status=''Retired''))
        THROW 51123, ''Create a Draft and approve it before retiring a program.'', 1;
    IF EXISTS (SELECT 1 FROM deleted d JOIN inserted i ON i.ProgramVersionId=d.ProgramVersionId WHERE d.Status=''Retired'' AND i.Status<>''Retired'')
        THROW 51111, ''A retired program cannot be reopened.'', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.TrainingCohorts c ON c.CohortId=i.CohortId WHERE i.Status=''Approved'' AND c.IsActive=0)
        THROW 51112, ''New approval requires an active cohort.'', 1;
END;');
-- TR_Stage3_ScopeIntegrity
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_ScopeIntegrity ON dbo.RoundTrainingScopes AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51113, ''Approved scopes are immutable and cannot be deleted.'', 1;
    IF EXISTS (SELECT 1 FROM inserted s JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.ProgramVersionId
        JOIN dbo.TrainingCohorts c ON c.CohortId=p.CohortId JOIN dbo.Majors m ON m.MajorId=p.MajorId
        LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=s.InternshipRoundId
        LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=s.ThesisRoundId
        WHERE p.Status<>''Approved'' OR c.IsActive=0 OR m.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId))
        THROW 51114, ''Scope must reference an approved program and a round in the same department.'', 1;
END;');
-- TR_Stage3_InternshipRoundsDepartment
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_InternshipRoundsDepartment ON dbo.InternshipRounds AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted r JOIN dbo.RoundTrainingScopes s ON s.InternshipRoundId=r.InternshipRoundId
        JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.ProgramVersionId JOIN dbo.Majors m ON m.MajorId=p.MajorId
        WHERE m.DepartmentId<>r.DepartmentId)
        THROW 51115, ''A scoped round cannot change to an incompatible department.'', 1;
END;');
-- TR_Stage3_ThesisRoundsDepartment
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_ThesisRoundsDepartment ON dbo.ThesisRounds AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted r JOIN dbo.RoundTrainingScopes s ON s.ThesisRoundId=r.ThesisRoundId
        JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.ProgramVersionId JOIN dbo.Majors m ON m.MajorId=p.MajorId
        WHERE m.DepartmentId<>r.DepartmentId)
        THROW 51115, ''A scoped round cannot change to an incompatible department.'', 1;
END;');
-- TR_Stage3_MajorDepartment
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_MajorDepartment ON dbo.Majors AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted m JOIN dbo.TrainingProgramVersions p ON p.MajorId=m.MajorId
        JOIN dbo.RoundTrainingScopes s ON s.ProgramVersionId=p.ProgramVersionId
        LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=s.InternshipRoundId
        LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=s.ThesisRoundId
        WHERE m.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId))
        THROW 51116, ''A major change would invalidate an approved training scope.'', 1;
END;');
-- TR_Stage3_StudentProgram
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_StudentProgram ON dbo.Students AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted s JOIN dbo.Classes c ON c.ClassId=s.ClassId
        JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.TrainingProgramVersionId
        WHERE p.Status=''Draft'' OR p.MajorId<>c.MajorId)
        THROW 51117, ''Student program must be approved and match the current major.'', 1;
END;');
-- TR_Stage3_ClassProgram
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_ClassProgram ON dbo.Classes AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted c JOIN dbo.Students s ON s.ClassId=c.ClassId
        JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.TrainingProgramVersionId WHERE p.MajorId<>c.MajorId)
        THROW 51118, ''Class major change would invalidate a student program mapping.'', 1;
END;');
-- TR_Stage3_BatchHistory
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_BatchHistory ON dbo.CourseEnrollmentBatches AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51119, ''Confirmed batch receipts are append-only.'', 1;
    IF EXISTS (SELECT 1 FROM inserted WHERE CreationTransactionId<>CURRENT_TRANSACTION_ID())
        THROW 51125, ''Batch transaction identity must be generated by the current database transaction.'', 1;
END;');
-- TR_Stage3_EnrollmentIntegrity
EXEC(N'CREATE TRIGGER dbo.TR_Stage3_EnrollmentIntegrity ON dbo.CourseEnrollments AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
        JOIN dbo.CourseEnrollmentBatches b WITH (UPDLOCK,HOLDLOCK) ON b.BatchId=i.BatchId
        WHERE d.EnrollmentId IS NULL AND b.CreationTransactionId<>CURRENT_TRANSACTION_ID())
        THROW 51126, ''Enrollments may only be added in the transaction that creates their batch.'', 1;
    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.EnrollmentId=d.EnrollmentId WHERE i.EnrollmentId IS NULL)
        THROW 51120, ''Course enrollment history cannot be deleted.'', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.EnrollmentId=i.EnrollmentId WHERE
        EXISTS (SELECT d.StudentId,d.ScopeId,d.BatchId,d.InternshipRoundId,d.ThesisRoundId
                EXCEPT SELECT i.StudentId,i.ScopeId,i.BatchId,i.InternshipRoundId,i.ThesisRoundId) OR
        (d.RegistrationStatus=''Withdrawn'' AND i.RegistrationStatus<>''Withdrawn''))
        THROW 51121, ''Enrollment identity/source is immutable and withdrawal cannot be silently reversed.'', 1;
    IF EXISTS (SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.EnrollmentId=i.EnrollmentId
        JOIN dbo.Students st ON st.StudentId=i.StudentId JOIN dbo.Users u ON u.UserId=st.StudentId
        JOIN dbo.Classes c ON c.ClassId=st.ClassId JOIN dbo.Majors m ON m.MajorId=c.MajorId
        JOIN dbo.RoundTrainingScopes s ON s.ScopeId=i.ScopeId JOIN dbo.TrainingProgramVersions p ON p.ProgramVersionId=s.ProgramVersionId
        JOIN dbo.TrainingCohorts tc ON tc.CohortId=p.CohortId
        LEFT JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=i.InternshipRoundId
        LEFT JOIN dbo.ThesisRounds tr ON tr.ThesisRoundId=i.ThesisRoundId
        WHERE d.EnrollmentId IS NULL AND (i.RegistrationStatus<>''Enrolled'' OR u.IsActive=0 OR p.Status<>''Approved'' OR tc.IsActive=0 OR st.TrainingProgramVersionId IS NULL OR
            st.TrainingProgramVersionId<>s.ProgramVersionId OR p.MajorId<>c.MajorId OR m.DepartmentId<>COALESCE(ir.DepartmentId,tr.DepartmentId) OR
            NOT EXISTS (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=st.StudentId AND r.RoleCode=''Student'')))
        THROW 51122, ''New enrollment requires an active Student and the authoritative matching program/scope.'', 1;
    -- GPA is intentionally not an INSERT rejection: the official list retains low-GPA students.
    -- Participation services recheck GPA 2.0..4.0, current mapping, schedule and enrollment.
    -- Service must atomically write the corresponding AuditLogs event, with current Admin authorization.
END;');
    COMMIT TRANSACTION;
    PRINT N'Approved additive schema applied; verify metadata and the matching application before resuming writers.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
