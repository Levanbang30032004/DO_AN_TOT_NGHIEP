-- Synthetic fixtures, executed only inside the named test database by the guarded runner.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @tag varchar(12)=LEFT(REPLACE(CONVERT(varchar(36),NEWID()),'-',''),12);
INSERT dbo.Roles(RoleCode,RoleName) SELECT v.Code,v.Code FROM (VALUES('Admin'),('Student'),('Lecturer'),('Employer'))v(Code)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles r WHERE r.RoleCode=v.Code);
INSERT dbo.Departments(DepartmentCode,DepartmentName) VALUES(@tag+'A',N'Native fixture A'); DECLARE @D int=SCOPE_IDENTITY();
INSERT dbo.Departments(DepartmentCode,DepartmentName) VALUES(@tag+'B',N'Native fixture B'); DECLARE @D2 int=SCOPE_IDENTITY();
INSERT dbo.Majors(DepartmentId,MajorCode,MajorName) VALUES(@D,@tag+'A',N'Native major'); DECLARE @M int=SCOPE_IDENTITY();
INSERT dbo.Majors(DepartmentId,MajorCode,MajorName) VALUES(@D2,@tag+'B',N'Native other major'); DECLARE @M2 int=SCOPE_IDENTITY();
INSERT dbo.Classes(MajorId,ClassName) VALUES(@M,@tag+'A'); DECLARE @C int=SCOPE_IDENTITY();
INSERT dbo.Classes(MajorId,ClassName) VALUES(@M2,@tag+'B'); DECLARE @C2 int=SCOPE_IDENTITY();
INSERT dbo.Users(Email,PasswordHash,FullName) VALUES(@tag+'admin@example.invalid','synthetic-not-a-login',N'Native Admin'); DECLARE @A int=SCOPE_IDENTITY();
INSERT dbo.UserRoles(UserId,RoleId) SELECT @A,RoleId FROM dbo.Roles WHERE RoleCode='Admin';
INSERT dbo.Users(Email,PasswordHash,FullName) VALUES(@tag+'s1@example.invalid','synthetic-not-a-login',N'Native Student 1'); DECLARE @S1 int=SCOPE_IDENTITY();
INSERT dbo.Users(Email,PasswordHash,FullName) VALUES(@tag+'s2@example.invalid','synthetic-not-a-login',N'Native Student 2'); DECLARE @S2 int=SCOPE_IDENTITY();
INSERT dbo.Users(Email,PasswordHash,FullName) VALUES(@tag+'s3@example.invalid','synthetic-not-a-login',N'Native Student 3'); DECLARE @S3 int=SCOPE_IDENTITY();
INSERT dbo.UserRoles(UserId,RoleId) SELECT v.Id,r.RoleId FROM (VALUES(@S1),(@S2),(@S3))v(Id) CROSS JOIN dbo.Roles r WHERE r.RoleCode='Student';
INSERT dbo.Students(StudentId,StudentCode,ClassId,GPA) VALUES(@S1,@tag+'1',@C,1.99),(@S2,@tag+'2',@C,2.00),(@S3,@tag+'3',@C,4.00);
INSERT dbo.AcademicTerms(AcademicYear,Semester,TermName,StartDate,EndDate) VALUES(@tag,1,N'Native term','20261101','20271231'); DECLARE @T int=SCOPE_IDENTITY();
INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd)
 VALUES(@T,@D,N'Native internship','20261101','20271201','20271202','20271231'); DECLARE @R int=SCOPE_IDENTITY();
INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd)
 VALUES(@T,@D,N'Native second internship','20261101','20271201','20271202','20271231'); DECLARE @R2 int=SCOPE_IDENTITY();
INSERT dbo.ThesisRounds(TermId,DepartmentId,RoundName,MaxGroupSize,TopicProposalEnd,RegistrationStart,RegistrationEnd)
 VALUES(@T,@D,N'Native thesis',3,'20261031','20261101','20271201'); DECLARE @TR int=SCOPE_IDENTITY();
INSERT dbo.TrainingCohorts(CohortCode,CohortName,CreatedByUserId) VALUES(@tag,N'Native cohort',@A); DECLARE @K int=SCOPE_IDENTITY();
INSERT dbo.TrainingProgramVersions(CohortId,MajorId,ProgramCode,ProgramName,VersionNumber,InternshipCredits,ThesisCredits,Status,CreatedByUserId)
 VALUES(@K,@M,'NATIVE',N'Native program',1,3.25,6.75,'Draft',@A); DECLARE @P int=SCOPE_IDENTITY();
INSERT dbo.TrainingProgramVersions(CohortId,MajorId,ProgramCode,ProgramName,VersionNumber,InternshipCredits,ThesisCredits,Status,CreatedByUserId)
 VALUES(@K,@M,'NATIVE',N'Native program draft',2,3.25,6.75,'Draft',@A); DECLARE @P2 int=SCOPE_IDENTITY();
UPDATE dbo.TrainingProgramVersions SET Status='Approved',SourceReference=N'Synthetic authority',ApprovedByUserId=@A,ApprovedAt=SYSUTCDATETIME() WHERE ProgramVersionId=@P;
UPDATE dbo.Students SET TrainingProgramVersionId=@P WHERE StudentId IN(@S1,@S2,@S3);
INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt)
 VALUES(@P,@R,N'Synthetic scope',@A,SYSUTCDATETIME()); DECLARE @SC int=SCOPE_IDENTITY();
INSERT dbo.RoundTrainingScopes(ProgramVersionId,ThesisRoundId,SourceReference,ApprovedByUserId,ApprovedAt)
 VALUES(@P,@TR,N'Synthetic scope',@A,SYSUTCDATETIME()); DECLARE @SCT int=SCOPE_IDENTITY();
INSERT dbo.CourseEnrollmentBatches(ScopeId,InputKind,SourceReference,SourceHash,ConfirmationKey,ReferenceFingerprint,ReceivedByUserId,ReceivedAt,ConfirmedByUserId,ConfirmedAt)
 VALUES(@SC,'Manual',N'Synthetic batch',CRYPT_GEN_RANDOM(32),NEWID(),CRYPT_GEN_RANDOM(32),@A,SYSUTCDATETIME(),@A,DATEADD(second,1,SYSUTCDATETIME())); DECLARE @B int=SCOPE_IDENTITY();
SELECT @A A,@D D,@D2 D2,@M M,@M2 M2,@C C,@C2 C2,@S1 S1,@S2 S2,@S3 S3,@T T,@R R,@R2 R2,@TR TR,@K K,@P P,@P2 P2,@SC SC,@SCT SCT,@B B;
