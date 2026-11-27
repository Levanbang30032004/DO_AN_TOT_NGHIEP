-- CLEAN BASELINE DRAFT, 27/11/2026. 30 current tables, no account/academic data.
-- Source: workspace reviewed DDL. Not native-validated. Not an approved migration.
-- Do not run against the main database. Does not create or select a database.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @ApplyReviewedDraft bit = 0;
IF @ApplyReviewedDraft = 0
BEGIN
    PRINT N'DRAFT: requires DBA review and a separately authorized empty test database.';
    RETURN;
END;
IF DB_NAME() = N'DO_AN_TOT_NGHIEP' OR DB_NAME() NOT LIKE N'DO[_]AN[_]STAGE1[_]TEST[_]%'
    THROW 51000, 'Refusing any database other than an authorized named test database.', 1;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 51001, 'An empty test database is required; existing tables will not be modified.', 1;
BEGIN TRY
    BEGIN TRANSACTION;
CREATE TABLE Departments (
    DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
    DepartmentCode VARCHAR(20) NOT NULL UNIQUE,
    DepartmentName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500)
);

-- Bảng 2: Ngành đào tạo
CREATE TABLE Majors (
    MajorId INT IDENTITY(1,1) PRIMARY KEY,
    DepartmentId INT NOT NULL FOREIGN KEY REFERENCES Departments(DepartmentId),
    MajorCode VARCHAR(20) NOT NULL UNIQUE,
    MajorName NVARCHAR(150) NOT NULL
);

-- Bảng 3: Lớp hành chính (VD: 63K3)
CREATE TABLE Classes (
    ClassId INT IDENTITY(1,1) PRIMARY KEY,
    MajorId INT NOT NULL FOREIGN KEY REFERENCES Majors(MajorId),
    ClassName VARCHAR(50) NOT NULL UNIQUE,
    CohortYear VARCHAR(20)
);

-- Bảng 4: Năm học - Học kỳ
CREATE TABLE AcademicTerms (
    TermId INT IDENTITY(1,1) PRIMARY KEY,
    AcademicYear VARCHAR(20) NOT NULL,
    Semester INT NOT NULL CHECK (Semester IN (1, 2, 3)),
    TermName NVARCHAR(100) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    IsCurrent BIT NOT NULL DEFAULT 0,
    CONSTRAINT CHK_AcademicTerms_Dates CHECK (EndDate >= StartDate),
    CONSTRAINT UQ_AcademicYear_Semester UNIQUE (AcademicYear, Semester)
);

-- Bảng 5: Tài khoản người dùng
CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Email VARCHAR(150) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    PhoneNumber VARCHAR(20),
    AvatarUrl VARCHAR(500),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Bảng 6: Danh mục Vai trò (Admin, Student, Lecturer, Employer)
CREATE TABLE Roles (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleCode VARCHAR(50) NOT NULL UNIQUE,
    RoleName NVARCHAR(100) NOT NULL
);

-- Bảng 7: Phân quyền người dùng (Hỗ trợ 1 người nhiều vai trò)
CREATE TABLE UserRoles (
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId) ON DELETE CASCADE,
    RoleId INT NOT NULL FOREIGN KEY REFERENCES Roles(RoleId) ON DELETE CASCADE,
    AssignedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    PRIMARY KEY (UserId, RoleId)
);

-- Bảng 8: Hồ sơ Sinh viên
CREATE TABLE Students (
    StudentId INT PRIMARY KEY FOREIGN KEY REFERENCES Users(UserId) ON DELETE CASCADE,
    StudentCode VARCHAR(20) NOT NULL UNIQUE,
    ClassId INT NOT NULL FOREIGN KEY REFERENCES Classes(ClassId),
    GPA DECIMAL(3, 2) CHECK (GPA >= 0 AND GPA <= 4.00),
    AccumulatedCredits INT NOT NULL DEFAULT 0 CHECK (AccumulatedCredits >= 0),
    Skills NVARCHAR(500),
    DefaultCvUrl VARCHAR(500)
);

-- Bảng 9: Hồ sơ Giảng viên
CREATE TABLE Lecturers (
    LecturerId INT PRIMARY KEY FOREIGN KEY REFERENCES Users(UserId) ON DELETE CASCADE,
    LecturerCode VARCHAR(20) NOT NULL UNIQUE,
    DepartmentId INT NOT NULL FOREIGN KEY REFERENCES Departments(DepartmentId),
    AcademicDegree NVARCHAR(50),
    Specialization NVARCHAR(300),
    MaxInternshipQuota INT NOT NULL DEFAULT 15 CHECK (MaxInternshipQuota >= 0),
    MaxThesisQuota INT NOT NULL DEFAULT 8 CHECK (MaxThesisQuota >= 0)
);

-- Bảng 10: Hồ sơ Doanh nghiệp
CREATE TABLE Companies (
    CompanyId INT PRIMARY KEY FOREIGN KEY REFERENCES Users(UserId) ON DELETE CASCADE,
    CompanyName NVARCHAR(200) NOT NULL,
    TaxCode VARCHAR(50),
    Industry NVARCHAR(150),
    Address NVARCHAR(300),
    Website VARCHAR(200),
    ContactPerson NVARCHAR(100),
    ContactPosition NVARCHAR(100),
    Description NVARCHAR(MAX),
    VerificationStatus VARCHAR(30) NOT NULL DEFAULT 'Pending' CHECK (VerificationStatus IN ('Pending', 'Approved', 'Rejected')),
    -- Admin duyet doanh nghiep; service lay UserId tu phien va kiem tra role.
    VerifiedByUserId INT NULL,
    CONSTRAINT FK_Companies_VerifiedByUser FOREIGN KEY (VerifiedByUserId)
        REFERENCES Users(UserId)
);

-- ===================================================================================
-- MODULE 2: INTERNSHIP MANAGEMENT (QUẢN LÝ THỰC TẬP) - 6 BẢNG
-- ===================================================================================

-- Bảng 11: Đợt Thực tập
CREATE TABLE InternshipRounds (
    InternshipRoundId INT IDENTITY(1,1) PRIMARY KEY,
    TermId INT NOT NULL FOREIGN KEY REFERENCES AcademicTerms(TermId),
    DepartmentId INT NOT NULL FOREIGN KEY REFERENCES Departments(DepartmentId),
    RoundName NVARCHAR(150) NOT NULL,
    RegistrationStart DATETIME2 NOT NULL,
    RegistrationEnd DATETIME2 NOT NULL,
    InternshipStart DATE NOT NULL,
    InternshipEnd DATE NOT NULL,
    Status VARCHAR(30) NOT NULL DEFAULT 'Draft' CHECK (Status IN ('Draft', 'Open', 'InProgress', 'Closed')),
    CONSTRAINT CHK_InternshipRounds_Dates CHECK (InternshipEnd >= InternshipStart AND RegistrationEnd >= RegistrationStart)
);

-- Bảng 12: Vị trí Tuyển dụng Thực tập
CREATE TABLE InternshipPositions (
    PositionId INT IDENTITY(1,1) PRIMARY KEY,
    InternshipRoundId INT NOT NULL FOREIGN KEY REFERENCES InternshipRounds(InternshipRoundId),
    CompanyId INT NOT NULL FOREIGN KEY REFERENCES Companies(CompanyId),
    Title NVARCHAR(250) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    Requirements NVARCHAR(MAX) NOT NULL,
    Benefits NVARCHAR(MAX),
    WorkLocation NVARCHAR(250),
    Quota INT NOT NULL DEFAULT 1 CHECK (Quota > 0),
    Deadline DATETIME2 NOT NULL,
    ApprovalStatus VARCHAR(30) NOT NULL DEFAULT 'Pending' CHECK (ApprovalStatus IN ('Pending', 'Approved', 'Rejected', 'Closed')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Bảng 13: Hồ sơ Ứng tuyển Thực tập
CREATE TABLE InternshipApplications (
    ApplicationId INT IDENTITY(1,1) PRIMARY KEY,
    PositionId INT NOT NULL FOREIGN KEY REFERENCES InternshipPositions(PositionId) ON DELETE CASCADE,
    StudentId INT NOT NULL FOREIGN KEY REFERENCES Students(StudentId),
    CvFileUrl VARCHAR(500) NOT NULL,
    CoverLetter NVARCHAR(MAX),
    AppliedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Status VARCHAR(30) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Interview', 'Offered', 'Rejected', 'Confirmed', 'Withdrawn')),
    EmployerNote NVARCHAR(500),
    CONSTRAINT UQ_InternshipApp UNIQUE (PositionId, StudentId)
);

-- Bảng 14: Phân công Thực tập chính thức
-- Logic app: neu co ApplicationId thi kiem tra ung tuyen da Confirmed, dung StudentId/CompanyId/round; kiem tra Quota.
CREATE TABLE InternshipPlacements (
    PlacementId INT IDENTITY(1,1) PRIMARY KEY,
    InternshipRoundId INT NOT NULL FOREIGN KEY REFERENCES InternshipRounds(InternshipRoundId),
    StudentId INT NOT NULL FOREIGN KEY REFERENCES Students(StudentId),
    CompanyId INT NULL FOREIGN KEY REFERENCES Companies(CompanyId),
    ApplicationId INT NULL FOREIGN KEY REFERENCES InternshipApplications(ApplicationId), -- NULL: tu tim noi thuc tap
    ExternalCompanyName NVARCHAR(200) NULL,
    ExternalCompanyAddress NVARCHAR(300) NULL,
    EnterpriseSupervisorName NVARCHAR(100),
    EnterpriseSupervisorEmail VARCHAR(150),
    EnterpriseSupervisorPhone VARCHAR(20),
    SupervisorLecturerId INT NULL FOREIGN KEY REFERENCES Lecturers(LecturerId),
    AcceptanceLetterUrl VARCHAR(500),
    InternshipPlanUrl VARCHAR(500),
    Status VARCHAR(30) NOT NULL DEFAULT 'PendingApproval' CHECK (Status IN ('PendingApproval', 'Active', 'Completed', 'Dropped')),
    FinalScore DECIMAL(4, 2) NULL CHECK (FinalScore IS NULL OR (FinalScore >= 0 AND FinalScore <= 10.00)),
    CONSTRAINT UQ_Student_InternshipRound UNIQUE (InternshipRoundId, StudentId),
    CONSTRAINT CHK_Placement_CompanySource CHECK (
        (CompanyId IS NOT NULL AND ExternalCompanyName IS NULL) OR
        (CompanyId IS NULL AND NULLIF(LTRIM(RTRIM(ExternalCompanyName)), N'') IS NOT NULL)
    ),
    CONSTRAINT CHK_Placement_Application CHECK (ApplicationId IS NULL OR CompanyId IS NOT NULL)
);

-- Bảng 15: Nhật ký Thực tập Hằng tuần
CREATE TABLE InternshipDiaries (
    DiaryId INT IDENTITY(1,1) PRIMARY KEY,
    PlacementId INT NOT NULL FOREIGN KEY REFERENCES InternshipPlacements(PlacementId) ON DELETE CASCADE,
    WeekNumber INT NOT NULL CHECK (WeekNumber BETWEEN 1 AND 52),
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    TasksPerformed NVARCHAR(MAX) NOT NULL,
    ResultsAchieved NVARCHAR(MAX),
    Difficulties NVARCHAR(MAX),
    SubmittedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    EnterpriseComment NVARCHAR(500),
    IsConfirmedByEnterprise BIT NOT NULL DEFAULT 0,
    LecturerFeedback NVARCHAR(500),
    CONSTRAINT UQ_InternshipDiary_Week UNIQUE (PlacementId, WeekNumber),
    CONSTRAINT CHK_InternshipDiary_Dates CHECK (EndDate >= StartDate)
);

-- Bảng 16: Báo cáo Thực tập Định kỳ & Cuối kỳ
CREATE TABLE InternshipReports (
    ReportId INT IDENTITY(1,1) PRIMARY KEY,
    PlacementId INT NOT NULL FOREIGN KEY REFERENCES InternshipPlacements(PlacementId) ON DELETE CASCADE,
    ReportType VARCHAR(30) NOT NULL CHECK (ReportType IN ('Outline', 'Midterm', 'Final')),
    VersionNumber INT NOT NULL DEFAULT 1 CHECK (VersionNumber >= 1),
    FileUrl VARCHAR(500) NOT NULL,
    StudentNote NVARCHAR(500),
    SubmittedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Status VARCHAR(30) NOT NULL DEFAULT 'Submitted' CHECK (Status IN ('Submitted', 'RevisionRequired', 'Approved')),
    CONSTRAINT UQ_InternshipReport_Version UNIQUE (PlacementId, ReportType, VersionNumber)
);

-- ===================================================================================
-- MODULE 3: THESIS MANAGEMENT (QUẢN LÝ KHÓA LUẬN CÁ NHÂN & NHÓM) - 7 BẢNG
-- ===================================================================================

-- Bảng 17: Đợt Khóa luận Tốt nghiệp
CREATE TABLE ThesisRounds (
    ThesisRoundId INT IDENTITY(1,1) PRIMARY KEY,
    TermId INT NOT NULL FOREIGN KEY REFERENCES AcademicTerms(TermId),
    DepartmentId INT NOT NULL FOREIGN KEY REFERENCES Departments(DepartmentId),
    RoundName NVARCHAR(150) NOT NULL,
    MaxGroupSize INT NOT NULL DEFAULT 3 CHECK (MaxGroupSize >= 1),
    TopicProposalEnd DATETIME2 NOT NULL,
    RegistrationStart DATETIME2 NOT NULL,
    RegistrationEnd DATETIME2 NOT NULL,
    DefenseDate DATE NULL,
    Status VARCHAR(30) NOT NULL DEFAULT 'Draft' CHECK (Status IN ('Draft', 'Open', 'InProgress', 'Defense', 'Closed')),
    CONSTRAINT CHK_ThesisRounds_Dates CHECK (RegistrationEnd >= RegistrationStart)
);

-- Bảng 18: Danh sách Đề tài Khóa luận
CREATE TABLE ThesisTopics (
    TopicId INT IDENTITY(1,1) PRIMARY KEY,
    ThesisRoundId INT NOT NULL FOREIGN KEY REFERENCES ThesisRounds(ThesisRoundId),
    LecturerId INT NULL FOREIGN KEY REFERENCES Lecturers(LecturerId), -- de tai SV de xuat co the chua co GV
    ProposedByStudentId INT NULL FOREIGN KEY REFERENCES Students(StudentId),
    Title NVARCHAR(300) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    Requirements NVARCHAR(MAX),
    Technologies NVARCHAR(300),
    MaxGroupCount INT NOT NULL DEFAULT 1 CHECK (MaxGroupCount >= 1),
    MaxStudentsPerGroup INT NOT NULL DEFAULT 1 CHECK (MaxStudentsPerGroup >= 1),
    ApprovalStatus VARCHAR(30) NOT NULL DEFAULT 'Pending' CHECK (ApprovalStatus IN ('Pending', 'RevisionRequired', 'Approved', 'Rejected')),
    DepartmentHeadNote NVARCHAR(500), -- Ten cot lich su; nay la ghi chu xet duyet cua Admin.
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CHK_Topic_Proposer CHECK (LecturerId IS NOT NULL OR ProposedByStudentId IS NOT NULL),
    CONSTRAINT UQ_Topic_Round UNIQUE (TopicId, ThesisRoundId)
);

-- Bảng 19: Nhóm Thực hiện Khóa luận (Đã bỏ AssignedTopicId để lấy duy nhất từ ThesisRegistrations)
CREATE TABLE ThesisGroups (
    GroupId INT IDENTITY(1,1) PRIMARY KEY,
    ThesisRoundId INT NOT NULL FOREIGN KEY REFERENCES ThesisRounds(ThesisRoundId),
    GroupName NVARCHAR(150) NOT NULL,
    GroupType VARCHAR(20) NOT NULL CHECK (GroupType IN ('Individual', 'Group')),
    SupervisorLecturerId INT NULL FOREIGN KEY REFERENCES Lecturers(LecturerId),
    ReviewerLecturerId INT NULL FOREIGN KEY REFERENCES Lecturers(LecturerId),
    Status VARCHAR(30) NOT NULL DEFAULT 'Forming' CHECK (Status IN ('Forming', 'Registered', 'InProgress', 'DefenseAllowed', 'Completed', 'Failed')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Group_Round UNIQUE (GroupId, ThesisRoundId)
);

-- Bảng 20: Thành viên Nhóm Khóa luận
-- Logic app: so thanh vien active <= ThesisRounds.MaxGroupSize va Topics.MaxStudentsPerGroup;
-- Individual chi co 1 active member; nguoi Leader phai la thanh vien active.
CREATE TABLE ThesisGroupMembers (
    GroupMemberId INT IDENTITY(1,1) PRIMARY KEY,
    GroupId INT NOT NULL,
    ThesisRoundId INT NOT NULL,
    StudentId INT NOT NULL FOREIGN KEY REFERENCES Students(StudentId),
    MemberRole VARCHAR(20) NOT NULL DEFAULT 'Member' CHECK (MemberRole IN ('Leader', 'Member')),
    MemberStatus VARCHAR(20) NOT NULL DEFAULT 'Active' CHECK (MemberStatus IN ('Invited', 'Active', 'Left')),
    FinalIndividualScore DECIMAL(4, 2) NULL CHECK (FinalIndividualScore IS NULL OR (FinalIndividualScore >= 0 AND FinalIndividualScore <= 10.00)),
    JoinedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LeftAt DATETIME2 NULL,
    CONSTRAINT UQ_GroupMembers_Student UNIQUE (GroupId, StudentId),
    CONSTRAINT CHK_GroupMembers_LeftAt CHECK (LeftAt IS NULL OR LeftAt >= JoinedAt),
    CONSTRAINT FK_GroupMembers_Group_SameRound FOREIGN KEY (GroupId, ThesisRoundId)
        REFERENCES ThesisGroups(GroupId, ThesisRoundId) ON DELETE CASCADE
);

-- Bảng 21: Đăng ký Nguyện vọng & Chốt Đề tài chính thức (Status = 'Approved')
-- Logic app: chi duyet de tai da Approved, kiem tra MaxGroupCount va gioi han nhom.
-- Khi duyet dong thoi, dung transaction SERIALIZABLE/lock de tranh vuot chi tieu.
CREATE TABLE ThesisRegistrations (
    RegistrationId INT IDENTITY(1,1) PRIMARY KEY,
    ThesisRoundId INT NOT NULL,
    GroupId INT NOT NULL,
    TopicId INT NOT NULL,
    PriorityOrder INT NOT NULL DEFAULT 1 CHECK (PriorityOrder BETWEEN 1 AND 3),
    LecturerPreferenceRank INT NULL CHECK (LecturerPreferenceRank IS NULL OR LecturerPreferenceRank >= 1),
    Status VARCHAR(30) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Approved', 'Rejected', 'Cancelled')),
    RegisteredAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ApprovedAt DATETIME2 NULL,
    CONSTRAINT FK_Registrations_Group_SameRound FOREIGN KEY (GroupId, ThesisRoundId)
        REFERENCES ThesisGroups(GroupId, ThesisRoundId) ON DELETE CASCADE,
    CONSTRAINT FK_Registrations_Topic_SameRound FOREIGN KEY (TopicId, ThesisRoundId)
        REFERENCES ThesisTopics(TopicId, ThesisRoundId),
    CONSTRAINT UQ_Registration_Group_Topic UNIQUE (GroupId, TopicId),
    CONSTRAINT UQ_Registration_Group_Priority UNIQUE (GroupId, PriorityOrder)
);

-- Bảng 22: Các Mốc Tiến độ Khóa luận (Milestones)
CREATE TABLE ThesisMilestones (
    MilestoneId INT IDENTITY(1,1) PRIMARY KEY,
    ThesisRoundId INT NOT NULL FOREIGN KEY REFERENCES ThesisRounds(ThesisRoundId) ON DELETE CASCADE,
    MilestoneName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(MAX),
    DueDate DATETIME2 NOT NULL,
    OrderIndex INT NOT NULL DEFAULT 1 CHECK (OrderIndex >= 1),
    CONSTRAINT UQ_Milestone_Round UNIQUE (MilestoneId, ThesisRoundId)
);

-- Bảng 23: Nộp Báo cáo Tiến độ & Quản lý Phiên bản Tài liệu Khóa luận
CREATE TABLE ThesisSubmissions (
    SubmissionId INT IDENTITY(1,1) PRIMARY KEY,
    ThesisRoundId INT NOT NULL,
    GroupId INT NOT NULL,
    MilestoneId INT NOT NULL,
    SubmittedByStudentId INT NOT NULL FOREIGN KEY REFERENCES Students(StudentId),
    VersionNumber INT NOT NULL DEFAULT 1 CHECK (VersionNumber >= 1),
    ReportFileUrl VARCHAR(500) NOT NULL,
    SourceCodeUrl VARCHAR(500) NULL,
    ChangeLogNote NVARCHAR(500),
    SubmittedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    -- IsLate khong luu trung: tinh bang SubmittedAt > ThesisMilestones.DueDate
    Status VARCHAR(30) NOT NULL DEFAULT 'Submitted' CHECK (Status IN ('Submitted', 'NeedsRevision', 'Approved')),
    CONSTRAINT FK_Submissions_Group_SameRound FOREIGN KEY (GroupId, ThesisRoundId)
        REFERENCES ThesisGroups(GroupId, ThesisRoundId) ON DELETE CASCADE,
    CONSTRAINT FK_Submissions_Milestone_SameRound FOREIGN KEY (MilestoneId, ThesisRoundId)
        REFERENCES ThesisMilestones(MilestoneId, ThesisRoundId),
    CONSTRAINT UQ_ThesisSubmission_Version UNIQUE (GroupId, MilestoneId, VersionNumber)
);

-- ===================================================================================
-- MODULE 4: EVALUATION, FEEDBACK & SYSTEM (ĐÁNH GIÁ, PHẢN HỒI & HỆ THỐNG) - 7 BẢNG
-- ===================================================================================

-- Bảng 24: Lịch sử Nhận xét / Phản hồi trên từng Phiên bản Báo cáo
CREATE TABLE SubmissionFeedbacks (
    FeedbackId INT IDENTITY(1,1) PRIMARY KEY,
    AuthorUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    InternshipReportId INT NULL FOREIGN KEY REFERENCES InternshipReports(ReportId),
    ThesisSubmissionId INT NULL FOREIGN KEY REFERENCES ThesisSubmissions(SubmissionId) ON DELETE CASCADE,
    FeedbackContent NVARCHAR(MAX) NOT NULL,
    RequireRevision BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CHK_Feedback_Target CHECK (
        (InternshipReportId IS NOT NULL AND ThesisSubmissionId IS NULL) OR
        (InternshipReportId IS NULL AND ThesisSubmissionId IS NOT NULL)
    )
);

-- Bảng 25: Mẫu Phiếu Đánh giá (Rubric Templates)
CREATE TABLE RubricTemplates (
    TemplateId INT IDENTITY(1,1) PRIMARY KEY,
    TemplateName NVARCHAR(200) NOT NULL,
    ModuleType VARCHAR(20) NOT NULL CHECK (ModuleType IN ('Internship', 'Thesis')),
    EvaluatorType VARCHAR(30) NOT NULL CHECK (EvaluatorType IN ('Enterprise', 'InternshipLecturer', 'ThesisSupervisor', 'ThesisReviewer')),
    IsActive BIT NOT NULL DEFAULT 1
);

-- Bảng 26: Tiêu chí Đánh giá Chi tiết (Rubric Criteria)
CREATE TABLE RubricCriteria (
    CriteriaId INT IDENTITY(1,1) PRIMARY KEY,
    TemplateId INT NOT NULL FOREIGN KEY REFERENCES RubricTemplates(TemplateId) ON DELETE CASCADE,
    CriteriaName NVARCHAR(250) NOT NULL,
    MaxScore DECIMAL(4, 2) NOT NULL DEFAULT 10.00 CHECK (MaxScore > 0 AND MaxScore <= 10.00),
    WeightPercent DECIMAL(5, 2) NOT NULL CHECK (WeightPercent > 0 AND WeightPercent <= 100.00),
    OrderIndex INT NOT NULL DEFAULT 1 CHECK (OrderIndex >= 1),
    CONSTRAINT UQ_RubricCriterion_Template UNIQUE (CriteriaId, TemplateId)
);

-- Bảng 27: Phiếu Chấm điểm Tổng hợp
-- Logic app: EvaluatorType phai dung vai tro; StudentId (ThesisIndividual) phai thuoc nhom;
-- InternshipStudent lay sinh vien qua PlacementId, khong luu StudentId trung lap.
CREATE TABLE Evaluations (
    EvaluationId INT IDENTITY(1,1) PRIMARY KEY,
    TemplateId INT NOT NULL FOREIGN KEY REFERENCES RubricTemplates(TemplateId),
    EvaluatorUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    EvaluationTarget VARCHAR(30) NOT NULL CHECK (EvaluationTarget IN ('InternshipStudent', 'ThesisGroup', 'ThesisIndividual')),
    InternshipPlacementId INT NULL FOREIGN KEY REFERENCES InternshipPlacements(PlacementId),
    ThesisGroupId INT NULL FOREIGN KEY REFERENCES ThesisGroups(GroupId),
    StudentId INT NULL FOREIGN KEY REFERENCES Students(StudentId),
    TotalScore DECIMAL(4, 2) NOT NULL CHECK (TotalScore >= 0 AND TotalScore <= 10.00),
    GeneralComment NVARCHAR(MAX),
    EvaluatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Evaluation_Template UNIQUE (EvaluationId, TemplateId),
    CONSTRAINT CHK_Evaluations_Logic CHECK (
        (EvaluationTarget = 'InternshipStudent' AND InternshipPlacementId IS NOT NULL AND StudentId IS NULL AND ThesisGroupId IS NULL) OR
        (EvaluationTarget = 'ThesisGroup' AND ThesisGroupId IS NOT NULL AND StudentId IS NULL AND InternshipPlacementId IS NULL) OR
        (EvaluationTarget = 'ThesisIndividual' AND ThesisGroupId IS NOT NULL AND StudentId IS NOT NULL AND InternshipPlacementId IS NULL)
    )
);

-- Bảng 28: Điểm Chi tiết Từng Tiêu chí
-- Logic app: Score <= RubricCriteria.MaxScore; tong WeightPercent cua template = 100;
-- TotalScore = SUM(Score / MaxScore * WeightPercent / 100 * 10), lam tron 2 chu so.
-- Vi rang buoc lien bang khong viet duoc CHECK don gian, kiem tra o service C#.
CREATE TABLE EvaluationScores (
    ScoreId INT IDENTITY(1,1) PRIMARY KEY,
    EvaluationId INT NOT NULL,
    CriteriaId INT NOT NULL,
    TemplateId INT NOT NULL, -- dam bao tieu chi va phieu cham chung rubric
    Score DECIMAL(4, 2) NOT NULL CHECK (Score >= 0 AND Score <= 10.00),
    Note NVARCHAR(300),
    CONSTRAINT UQ_Evaluation_Criteria UNIQUE (EvaluationId, CriteriaId),
    CONSTRAINT FK_Scores_Evaluation_Template FOREIGN KEY (EvaluationId, TemplateId)
        REFERENCES Evaluations(EvaluationId, TemplateId) ON DELETE CASCADE,
    CONSTRAINT FK_Scores_Criteria_Template FOREIGN KEY (CriteriaId, TemplateId)
        REFERENCES RubricCriteria(CriteriaId, TemplateId)
);

-- Bảng 29: Thông báo Hệ thống
CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    RecipientUserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId) ON DELETE CASCADE,
    Title NVARCHAR(200) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    TargetUrl VARCHAR(500) NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Bảng 30: Nhật ký Hoạt động (Audit Logs)
-- Khong ghi mat khau/hash, token, thong tin nhay cam vao DetailDescription.
CREATE TABLE AuditLogs (
    LogId BIGINT IDENTITY(1,1) PRIMARY KEY,
    ActorUserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    ActionType VARCHAR(100) NOT NULL,
    EntityName VARCHAR(100) NOT NULL,
    EntityId VARCHAR(50) NULL,
    DetailDescription NVARCHAR(MAX),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- ===================================================================================
-- UNIQUE FILTERED INDEXES & PERFORMANCE INDEXES
-- ===================================================================================

-- 1. Một sinh viên chỉ thuộc 1 nhóm khóa luận đang hoạt động trong cùng 1 đợt
CREATE UNIQUE NONCLUSTERED INDEX UQ_ActiveStudent_Per_ThesisRound
ON ThesisGroupMembers(ThesisRoundId, StudentId)
WHERE MemberStatus = 'Active';

-- 2. Mỗi nhóm khóa luận chỉ có duy nhất 1 Nhóm trưởng (Leader) đang hoạt động
CREATE UNIQUE NONCLUSTERED INDEX UQ_OneActiveLeader_Per_Group
ON ThesisGroupMembers(GroupId)
WHERE MemberRole = 'Leader' AND MemberStatus = 'Active';

-- 3. Mỗi nhóm chỉ có duy nhất 1 nguyện vọng đề tài được duyệt chính thức (Approved)
CREATE UNIQUE NONCLUSTERED INDEX UQ_OneApprovedTopic_Per_Group
ON ThesisRegistrations(GroupId)
WHERE Status = 'Approved';

-- 4. Khong duoc dung mot ho so ung tuyen cho hai dot thuc tap
CREATE UNIQUE NONCLUSTERED INDEX UQ_Placement_Application
ON InternshipPlacements(ApplicationId)
WHERE ApplicationId IS NOT NULL;

-- 5. Moi nguoi cham chi co 1 phieu / mau / doi tuong trong ban MVP
CREATE UNIQUE NONCLUSTERED INDEX UQ_Eval_Internship_ByEvaluator
ON Evaluations(InternshipPlacementId, EvaluatorUserId, TemplateId)
WHERE EvaluationTarget = 'InternshipStudent';

CREATE UNIQUE NONCLUSTERED INDEX UQ_Eval_ThesisGroup_ByEvaluator
ON Evaluations(ThesisGroupId, EvaluatorUserId, TemplateId)
WHERE EvaluationTarget = 'ThesisGroup';

CREATE UNIQUE NONCLUSTERED INDEX UQ_Eval_ThesisStudent_ByEvaluator
ON Evaluations(ThesisGroupId, StudentId, EvaluatorUserId, TemplateId)
WHERE EvaluationTarget = 'ThesisIndividual';

-- 6. Tra cuu nhanh nhat ky / bao cao
CREATE NONCLUSTERED INDEX IX_InternshipDiaries_Placement ON InternshipDiaries(PlacementId, WeekNumber);
CREATE NONCLUSTERED INDEX IX_ThesisSubmissions_Group_Milestone ON ThesisSubmissions(GroupId, MilestoneId, SubmittedAt);

-- Toan he thong chi co 1 hoc ky duoc danh dau hien tai.
CREATE UNIQUE NONCLUSTERED INDEX UQ_AcademicTerms_OneCurrent
ON AcademicTerms(IsCurrent) WHERE IsCurrent = 1;

CREATE NONCLUSTERED INDEX IX_InternshipPositions_Round_Status ON InternshipPositions(InternshipRoundId, ApprovalStatus);
CREATE NONCLUSTERED INDEX IX_ThesisTopics_Round_Status ON ThesisTopics(ThesisRoundId, ApprovalStatus);
CREATE NONCLUSTERED INDEX IX_Notifications_Recipient_Unread ON Notifications(RecipientUserId, IsRead) INCLUDE (CreatedAt);

-- ===================================================================================

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
-- No INSERT: use separately reviewed synthetic fixtures/catalog provisioning.
