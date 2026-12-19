-- The protected deployment runner supplies @target and owns the serializable
-- transaction. It validates full metadata, row counts and digests before commit.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0
    THROW 51731, 'Use the protected self-found deployment runner.', 1;
IF DB_NAME()<>@target OR @target NOT IN (
    'DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128',
    'DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_MAIN','DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_MAIN_FINAL',
    'DO_AN_STAGE1_TEST_RESTORE_SELF_FOUND_DEV')
    THROW 51732, 'Unexpected self-found deployment target.', 1;

BEGIN TRY
    DECLARE @requests int=OBJECT_ID(N'dbo.SelfFoundInternshipRequests',N'U');
    DECLARE @events int=OBJECT_ID(N'dbo.SelfFoundInternshipEvents',N'U');
    IF (@requests IS NULL AND @events IS NOT NULL) OR (@requests IS NOT NULL AND @events IS NULL)
        THROW 51733, 'Partial self-found upgrade. No repair is performed.', 1;
    IF @requests IS NOT NULL
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=@requests AND name='UX_SelfFound_Active' AND is_unique=1 AND has_filter=1 AND is_disabled=0)
           OR NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=@requests AND name='UX_SelfFound_Placement' AND is_unique=1 AND has_filter=1 AND is_disabled=0)
           OR NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=@events AND name='UX_SelfFoundEvents_Evaluation' AND is_unique=1 AND has_filter=1 AND is_disabled=0)
            THROW 51734, 'Existing self-found indexes do not match. No repair is performed.', 1;
        RETURN;
    END;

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

END TRY
BEGIN CATCH
    THROW;
END CATCH;
