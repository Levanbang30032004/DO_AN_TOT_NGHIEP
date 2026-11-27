-- WAITING_APPROVAL. Proposed history, not an executable feature or permission grant.
-- No UPDATE of Evaluations/EvaluationScores is included. Never run on the main DB.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @ApplyReviewedDraft bit = 0;
IF @ApplyReviewedDraft = 0
BEGIN
    PRINT N'DRAFT: approval and a separately authorized test environment are required.';
    RETURN;
END;
IF DB_NAME() = N'DO_AN_TOT_NGHIEP' OR DB_NAME() NOT LIKE N'DO[_]AN[_]STAGE1[_]TEST[_]%'
    THROW 51000, 'Refusing any database other than an authorized named test database.', 1;
IF OBJECT_ID(N'dbo.EvaluationCorrectionRequests', N'U') IS NOT NULL OR
   OBJECT_ID(N'dbo.EvaluationCorrectionEvents', N'U') IS NOT NULL
    THROW 51001, 'Draft tables already exist; no automatic replacement is allowed.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    CREATE TABLE dbo.EvaluationCorrectionRequests (
        RequestId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EvaluationCorrectionRequests PRIMARY KEY,
        EvaluationId int NOT NULL,
        RequestedByUserId int NOT NULL,
        RequestedAt datetime2 NOT NULL CONSTRAINT DF_Correction_Requested DEFAULT SYSUTCDATETIME(),
        Reason nvarchar(2000) NOT NULL,
        Status varchar(12) NOT NULL,
        OriginalSourceHash char(64) NOT NULL,
        OriginalSnapshot nvarchar(max) NOT NULL,
        ProposedSnapshot nvarchar(max) NOT NULL,
        DecisionByUserId int NULL,
        DecisionAt datetime2 NULL,
        DecisionReason nvarchar(2000) NULL,
        ApprovalExpiresAt datetime2 NULL,
        AppliedByUserId int NULL,
        AppliedAt datetime2 NULL,
        AppliedSnapshot nvarchar(max) NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT FK_Correction_Evaluation FOREIGN KEY (EvaluationId) REFERENCES dbo.Evaluations(EvaluationId),
        CONSTRAINT FK_Correction_Requester FOREIGN KEY (RequestedByUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT FK_Correction_Decider FOREIGN KEY (DecisionByUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT FK_Correction_Applier FOREIGN KEY (AppliedByUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_Correction_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
        CONSTRAINT CK_Correction_Status CHECK (Status IN ('Pending','Approved','Rejected','Applied')),
        CONSTRAINT CK_Correction_Json CHECK (ISJSON(OriginalSnapshot) = 1 AND ISJSON(ProposedSnapshot) = 1 AND
            (AppliedSnapshot IS NULL OR ISJSON(AppliedSnapshot) = 1)),
        CONSTRAINT CK_Correction_Decision CHECK (
            (Status = 'Pending' AND DecisionByUserId IS NULL AND DecisionAt IS NULL) OR
            (Status IN ('Approved','Rejected','Applied') AND DecisionByUserId IS NOT NULL AND DecisionAt IS NOT NULL
             AND DecisionReason IS NOT NULL AND LEN(LTRIM(RTRIM(DecisionReason))) > 0)),
        CONSTRAINT CK_Correction_Applied CHECK (
            (Status = 'Applied' AND AppliedByUserId IS NOT NULL AND AppliedAt IS NOT NULL AND AppliedSnapshot IS NOT NULL) OR
            (Status <> 'Applied' AND AppliedByUserId IS NULL AND AppliedAt IS NULL AND AppliedSnapshot IS NULL))
    );
    CREATE UNIQUE INDEX UX_Correction_OneOpenPerEvaluation ON dbo.EvaluationCorrectionRequests(EvaluationId)
        WHERE Status IN ('Pending','Approved');
    CREATE INDEX IX_Correction_StatusRequested ON dbo.EvaluationCorrectionRequests(Status, RequestedAt, RequestId);
    CREATE TABLE dbo.EvaluationCorrectionEvents (
        EventId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EvaluationCorrectionEvents PRIMARY KEY,
        RequestId bigint NOT NULL,
        ActorUserId int NOT NULL,
        EventType varchar(30) NOT NULL,
        EventAt datetime2 NOT NULL CONSTRAINT DF_CorrectionEvent_At DEFAULT SYSUTCDATETIME(),
        Reason nvarchar(2000) NOT NULL,
        Snapshot nvarchar(max) NOT NULL,
        OperationKey uniqueidentifier NOT NULL,
        CONSTRAINT FK_CorrectionEvent_Request FOREIGN KEY (RequestId) REFERENCES dbo.EvaluationCorrectionRequests(RequestId),
        CONSTRAINT FK_CorrectionEvent_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_CorrectionEvent_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
        CONSTRAINT CK_CorrectionEvent_Json CHECK (ISJSON(Snapshot) = 1),
        CONSTRAINT CK_CorrectionEvent_Type CHECK (EventType IN ('Requested','Approved','Rejected','Applied')),
        CONSTRAINT UX_CorrectionEvent_Operation UNIQUE (OperationKey)
    );
    CREATE INDEX IX_CorrectionEvent_Request ON dbo.EvaluationCorrectionEvents(RequestId, EventId);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
-- Pending policy: approval lifetime; permitted actor after reassignment; whether
-- changing rubric/comments is allowed; one/two-person approval.
-- Application must compute all publications actually depending on this sheet,
-- withdraw every affected result, recheck hashes/rowversions and append immutable
-- events atomically. Recompute and explicit republish follow in a separate action.
-- SQL CHECK cannot verify group membership, roles, rubric scores or publication
-- dependencies. Append-only event permissions/trigger need a reviewed design.
