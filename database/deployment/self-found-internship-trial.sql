-- Additive trial for the dedicated copy of the synthetic Stage3 database.
SET XACT_ABORT ON;
IF DB_NAME() <> N'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
    THROW 51701, 'This script is restricted to the self-found internship test database.', 1;
IF @@TRANCOUNT <> 0
    THROW 51702, 'Run the trial script outside an existing transaction.', 1;
BEGIN TRANSACTION;

CREATE TABLE dbo.SelfFoundInternshipRequests (
    Id int IDENTITY(1,1) CONSTRAINT PK_SelfFoundInternshipRequests PRIMARY KEY,
    StudentId int NOT NULL REFERENCES dbo.Students(StudentId),
    RoundId int NOT NULL REFERENCES dbo.InternshipRounds(InternshipRoundId),
    PlacementId int NULL REFERENCES dbo.InternshipPlacements(PlacementId),
    Status varchar(20) NOT NULL,
    CompanyName nvarchar(200) NOT NULL,
    Address nvarchar(300) NOT NULL,
    TaxCode nvarchar(30) NULL,
    Website nvarchar(300) NULL,
    Industry nvarchar(200) NULL,
    Position nvarchar(200) NOT NULL,
    Division nvarchar(200) NULL,
    WorkDescription nvarchar(4000) NOT NULL,
    StartDate date NULL,
    EndDate date NULL,
    MentorName nvarchar(150) NOT NULL,
    MentorTitle nvarchar(150) NULL,
    MentorPhone varchar(20) NOT NULL,
    MentorEmail nvarchar(150) NULL,
    AcceptanceKey nvarchar(255) NULL,
    PlanKey nvarchar(255) NULL,
    ExtraKey nvarchar(255) NULL,
    Pledged bit NOT NULL,
    SubmittedAt datetime2 NULL,
    ClosedAt datetime2 NULL,
    Version rowversion NOT NULL,
    CONSTRAINT CK_SelfFound_State CHECK (
       (ClosedAt IS NULL AND Status IN ('Draft','PendingApproval','NeedRevision','Approved')) OR
       (ClosedAt IS NOT NULL AND Status IN ('Rejected','Withdrawn'))),
    CONSTRAINT CK_SelfFound_Placement CHECK (
       (Status='Approved' AND PlacementId IS NOT NULL) OR (Status<>'Approved' AND PlacementId IS NULL)),
    CONSTRAINT CK_SelfFound_Dates CHECK (StartDate IS NULL OR EndDate IS NULL OR StartDate<=EndDate)
);
CREATE UNIQUE INDEX UX_SelfFound_Active ON dbo.SelfFoundInternshipRequests(RoundId,StudentId) WHERE ClosedAt IS NULL;
CREATE UNIQUE INDEX UX_SelfFound_Placement ON dbo.SelfFoundInternshipRequests(PlacementId) WHERE PlacementId IS NOT NULL;

CREATE TABLE dbo.SelfFoundInternshipEvents (
    Id int IDENTITY(1,1) CONSTRAINT PK_SelfFoundInternshipEvents PRIMARY KEY,
    RequestId int NOT NULL REFERENCES dbo.SelfFoundInternshipRequests(Id),
    ActorId int NOT NULL REFERENCES dbo.Users(UserId),
    OccurredAt datetime2 NOT NULL,
    Kind varchar(24) NOT NULL,
    Reason nvarchar(1000) NULL,
    Snapshot nvarchar(max) NULL,
    EvidenceKey nvarchar(255) NULL,
    EvaluationId int NULL REFERENCES dbo.Evaluations(EvaluationId)
);
CREATE INDEX IX_SelfFoundEvents_Request ON dbo.SelfFoundInternshipEvents(RequestId,Id);
CREATE UNIQUE INDEX UX_SelfFoundEvents_Evaluation ON dbo.SelfFoundInternshipEvents(EvaluationId) WHERE EvaluationId IS NOT NULL;
COMMIT;
