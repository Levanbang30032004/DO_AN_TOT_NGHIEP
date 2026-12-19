SET XACT_ABORT ON;
IF DB_NAME() <> N'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
    THROW 51741, 'Regression fixtures require the isolated self-found trial database.', 1;
IF EXISTS (SELECT 1 FROM dbo.Users WHERE Email='self-found-employer@example.invalid')
    THROW 51742, 'Existing regression data stays in place.', 1;
BEGIN TRANSACTION;
DECLARE @administrator int=(SELECT UserId FROM dbo.Users WHERE Email='self-found-admin@example.invalid');
DECLARE @lecturer int=(SELECT UserId FROM dbo.Users WHERE Email='self-found-lecturer@example.invalid');
DECLARE @student1 int=(SELECT UserId FROM dbo.Users WHERE Email='self-found-student@example.invalid');
DECLARE @student2 int=(SELECT UserId FROM dbo.Users WHERE Email='self-found-other-student@example.invalid');
DECLARE @program int=(SELECT TrainingProgramVersionId FROM dbo.Students WHERE StudentId=@student1);
DECLARE @term int,@department int;
SELECT @term=TermId,@department=DepartmentId FROM dbo.InternshipRounds WHERE RoundName=N'[TEST] Thực tập tự tìm';
DECLARE @now datetime2=SYSUTCDATETIME();
DECLARE @today date=CONVERT(date,DATEADD(hour,7,@now));
DECLARE @preferenceEnd datetime2=DATEADD(second,@windowSeconds,@now), @directEnd datetime2=DATEADD(hour,8,@now);

INSERT dbo.Users(Email,PasswordHash,FullName)
SELECT 'self-found-employer@example.invalid',PasswordHash,N'Kiểm thử - Doanh nghiệp có tài khoản' FROM dbo.Users WHERE UserId=@administrator;
DECLARE @employer int=SCOPE_IDENTITY();
INSERT dbo.UserRoles(UserId,RoleId) SELECT @employer,RoleId FROM dbo.Roles WHERE RoleCode='Employer';
DECLARE @companyRow table(CompanyId int);
INSERT dbo.Companies(EmployerUserId,CompanyName,VerificationStatus,PartnershipStatus,VerifiedByUserId)
OUTPUT inserted.CompanyId INTO @companyRow
VALUES (@employer,N'[TEST] Đơn vị tuyển dụng có tài khoản','Approved','Active',@administrator);
DECLARE @company int=(SELECT CompanyId FROM @companyRow);

DECLARE @rounds table (Channel varchar(12),RoundId int,Deadline datetime2);
INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd,Status)
VALUES (@term,@department,N'[TEST] Xung đột nguyện vọng và tự tìm',DATEADD(day,-1,@now),@preferenceEnd,@today,DATEADD(day,6,@today),'Open');
INSERT @rounds VALUES ('Preferences',SCOPE_IDENTITY(),@preferenceEnd);
INSERT dbo.InternshipRounds(TermId,DepartmentId,RoundName,RegistrationStart,RegistrationEnd,InternshipStart,InternshipEnd,Status)
VALUES (@term,@department,N'[TEST] Tuyển dụng và chấm điểm trực tuyến',DATEADD(day,-1,@now),@directEnd,@today,DATEADD(day,6,@today),'Open');
INSERT @rounds VALUES ('Recruitment',SCOPE_IDENTITY(),@directEnd);

INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt)
SELECT @program,RoundId,N'Test regression scope',@administrator,@now FROM @rounds;
INSERT dbo.CourseEnrollmentBatches(ScopeId,InputKind,SourceReference,SourceHash,ConfirmationKey,ReferenceFingerprint,ReceivedByUserId,ReceivedAt,ConfirmedByUserId,ConfirmedAt)
SELECT s.ScopeId,'Manual',N'Test regression batch',CRYPT_GEN_RANDOM(32),NEWID(),CRYPT_GEN_RANDOM(32),@administrator,@now,@administrator,@now
FROM dbo.RoundTrainingScopes s JOIN @rounds r ON r.RoundId=s.InternshipRoundId;
INSERT dbo.RoundLecturerQuotas(InternshipRoundId,LecturerId,StudentLimit,UpdatedByUserId,UpdatedAt)
SELECT RoundId,@lecturer,10,@administrator,@now FROM @rounds;
INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus,SupervisorLecturerId,AssignedByUserId,AssignedAt,AssignmentSource,AssignmentReason,AssignmentReference)
SELECT n.StudentId,s.ScopeId,b.BatchId,r.RoundId,'Enrolled',@lecturer,@administrator,@now,'Manual',N'Test regression supervision',N'SFT-REGRESSION'
FROM @rounds r JOIN dbo.RoundTrainingScopes s ON s.InternshipRoundId=r.RoundId JOIN dbo.CourseEnrollmentBatches b ON b.ScopeId=s.ScopeId
CROSS JOIN (VALUES(@student1),(@student2)) n(StudentId);
INSERT dbo.InternshipPositions(InternshipRoundId,CompanyId,Title,Description,Requirements,Quota,Deadline,ApprovalStatus,AllocationEnabled)
SELECT RoundId,@company,N'[TEST] Vị trí thực tập độc lập',N'Vị trí kiểm thử hồi quy.',N'Đúng phạm vi học phần.',2,Deadline,'Approved',1 FROM @rounds;
COMMIT;
SELECT r.Channel,r.RoundId,p.PositionId,CONVERT(varchar(33),r.Deadline,126)+'Z' AS DeadlineUtc
FROM @rounds r JOIN dbo.InternshipPositions p ON p.InternshipRoundId=r.RoundId WHERE p.CompanyId=@company;
