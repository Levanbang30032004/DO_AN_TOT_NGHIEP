-- @passwordHash is supplied by the local test runner.
SET XACT_ABORT ON;
IF DB_NAME() <> N'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
    THROW 51711, 'Test fixture may only be inserted into the dedicated clone.', 1;
IF EXISTS (SELECT 1 FROM dbo.Users WHERE Email LIKE 'self-found-%@example.invalid')
    THROW 51712, 'Existing synthetic accounts are preserved.', 1;
BEGIN TRANSACTION;
DECLARE @now datetime2=SYSUTCDATETIME(), @today date=CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME()));
DECLARE @department int, @term int, @major int;
SELECT @department=DepartmentId,@term=TermId FROM dbo.InternshipRounds WHERE InternshipRoundId=217;
SELECT TOP(1) @major=MajorId FROM dbo.Majors WHERE DepartmentId=@department ORDER BY MajorId;
IF @major IS NULL THROW 51713, 'Expected existing synthetic faculty and major.', 1;

DECLARE @accounts table(Id int,Email varchar(150));
INSERT dbo.Users(Email,PasswordHash,FullName)
OUTPUT inserted.UserId,inserted.Email INTO @accounts
VALUES ('self-found-admin@example.invalid',@passwordHash,N'Kiểm thử - Quản trị'),
       ('self-found-lecturer@example.invalid',@passwordHash,N'Kiểm thử - GVHD'),
       ('self-found-other-lecturer@example.invalid',@passwordHash,N'Kiểm thử - Giảng viên khác'),
       ('self-found-student@example.invalid',@passwordHash,N'Kiểm thử - Sinh viên tự tìm'),
       ('self-found-other-student@example.invalid',@passwordHash,N'Kiểm thử - Sinh viên khác'),
       ('self-found-no-enrollment@example.invalid',@passwordHash,N'Kiểm thử - Chưa có học phần');
DECLARE @admin int=(SELECT Id FROM @accounts WHERE Email='self-found-admin@example.invalid');
DECLARE @lecturer int=(SELECT Id FROM @accounts WHERE Email='self-found-lecturer@example.invalid');
DECLARE @otherLecturer int=(SELECT Id FROM @accounts WHERE Email='self-found-other-lecturer@example.invalid');
DECLARE @student int=(SELECT Id FROM @accounts WHERE Email='self-found-student@example.invalid');
DECLARE @otherStudent int=(SELECT Id FROM @accounts WHERE Email='self-found-other-student@example.invalid');
DECLARE @noEnrollment int=(SELECT Id FROM @accounts WHERE Email='self-found-no-enrollment@example.invalid');
INSERT dbo.UserRoles(UserId,RoleId) SELECT a.Id,r.RoleId FROM @accounts a JOIN dbo.Roles r
    ON r.RoleCode=CASE WHEN a.Id=@admin THEN 'Admin' WHEN a.Id IN (@lecturer,@otherLecturer) THEN 'Lecturer' ELSE 'Student' END;
INSERT dbo.TrainingCohorts(CohortCode,CohortName,CreatedByUserId) VALUES ('SFT26',N'Khóa kiểm thử tự tìm',@admin);
DECLARE @cohort int=SCOPE_IDENTITY();
INSERT dbo.Classes(MajorId,ClassName,CohortYear) VALUES (@major,'SFT26','SFT26');
DECLARE @class int=SCOPE_IDENTITY();
INSERT dbo.TrainingProgramVersions(CohortId,MajorId,ProgramCode,ProgramName,VersionNumber,InternshipCredits,ThesisCredits,Status,CreatedByUserId)
VALUES (@cohort,@major,'SFT26',N'Chương trình kiểm thử tự tìm',1,3,8,'Draft',@admin);
DECLARE @program int=SCOPE_IDENTITY();
UPDATE dbo.TrainingProgramVersions SET Status='Approved', SourceReference=N'Test authority',ApprovedByUserId=@admin,ApprovedAt=@now
WHERE ProgramVersionId=@program;
INSERT dbo.Lecturers(LecturerId,DepartmentId,LecturerCode,MaxInternshipQuota,MaxThesisQuota)
VALUES (@lecturer,@department,'SFT-GV01',10,5),(@otherLecturer,@department,'SFT-GV02',10,5);
INSERT dbo.Students(StudentId,StudentCode,ClassId,GPA,TrainingProgramVersionId)
VALUES (@student,'SFT-SV01',@class,3.50,@program),(@otherStudent,'SFT-SV02',@class,3.00,@program),(@noEnrollment,'SFT-SV03',@class,4,@program);
INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd,Status)
VALUES (@term,@department,N'[TEST] Thực tập tự tìm',DATEADD(day,-3,@now),DATEADD(day,-1,@now),@today,DATEADD(day,6,@today),'Open');
DECLARE @round int=SCOPE_IDENTITY();
INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt)
VALUES (@program,@round,N'Test self-found internship',@admin,@now);
DECLARE @scope int=SCOPE_IDENTITY();
INSERT dbo.CourseEnrollmentBatches(ScopeId,InputKind,SourceReference,SourceHash,ConfirmationKey,ReferenceFingerprint,ReceivedByUserId,ReceivedAt,ConfirmedByUserId,ConfirmedAt)
VALUES (@scope,'Manual',N'Test fixture',CRYPT_GEN_RANDOM(32),NEWID(),CRYPT_GEN_RANDOM(32),@admin,@now,@admin,@now);
DECLARE @batch int=SCOPE_IDENTITY();
INSERT dbo.RoundLecturerQuotas(InternshipRoundId,LecturerId,StudentLimit,UpdatedByUserId,UpdatedAt)
VALUES (@round,@lecturer,10,@admin,@now);
INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus,SupervisorLecturerId,AssignedByUserId,AssignedAt,AssignmentSource,AssignmentReason,AssignmentReference)
VALUES (@student,@scope,@batch,@round,'Enrolled',@lecturer,@admin,@now,'Manual',N'Test supervision',N'SFT-TEST'),
       (@otherStudent,@scope,@batch,@round,'Enrolled',@lecturer,@admin,@now,'Manual',N'Test supervision',N'SFT-TEST');
COMMIT;
SELECT @round AS RoundId,@admin AS AdminId,@lecturer AS LecturerId,@student AS StudentId,@otherStudent AS OtherStudentId;
