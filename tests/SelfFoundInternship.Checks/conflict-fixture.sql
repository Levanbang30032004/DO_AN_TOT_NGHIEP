SET XACT_ABORT ON;
IF DB_NAME() <> N'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
    THROW 51721, 'Conflict fixture requires the isolated self-found internship database.', 1;
BEGIN TRANSACTION;
DECLARE @company int = (SELECT TOP(1) c.CompanyId FROM dbo.Companies c JOIN dbo.Users u ON u.UserId=c.EmployerUserId
    JOIN dbo.UserRoles ur ON ur.UserId=u.UserId JOIN dbo.Roles r ON r.RoleId=ur.RoleId
    WHERE c.VerificationStatus='Approved' AND c.PartnershipStatus='Active' AND r.RoleCode='Employer' AND u.IsActive=1 ORDER BY c.CompanyId);
DECLARE @round int=(SELECT InternshipRoundId FROM dbo.InternshipRounds WHERE RoundName=N'[TEST] Thực tập tự tìm');
DECLARE @student int=(SELECT UserId FROM dbo.Users WHERE Email='self-found-other-student@example.invalid');
IF @company IS NULL OR @round IS NULL OR @student IS NULL OR EXISTS(SELECT 1 FROM dbo.InternshipPositions WHERE InternshipRoundId=@round AND Title=N'[TEST] Hồ sơ tuyển dụng đang chờ')
    THROW 51722, 'Unexpected fixture state; preserve existing rows.', 1;
INSERT dbo.InternshipPositions(InternshipRoundId,CompanyId,Title,Description,Requirements,Quota,Deadline,ApprovalStatus,AllocationEnabled)
VALUES (@round,@company,N'[TEST] Hồ sơ tuyển dụng đang chờ',N'Kiểm tra phát hiện xung đột.',N'Vị trí tổng hợp',2,DATEADD(day,-2,SYSUTCDATETIME()),'Approved',1);
DECLARE @position int=SCOPE_IDENTITY();
INSERT dbo.InternshipApplications(PositionId,StudentId,CvFileUrl,Status,AppliedAt)
VALUES (@position,@student,@cv,'Pending',DATEADD(day,-2,SYSUTCDATETIME()));
DECLARE @application int=SCOPE_IDENTITY();
COMMIT;
SELECT @application AS ApplicationId,@position AS PositionId;
