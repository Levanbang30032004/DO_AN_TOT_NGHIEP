-- SUPERSEDED 2026-11-28: owner replaced debt verification with GPA >= 2.0 and accepted course enrollment.
-- Historical text below is retained for traceability only. Do not remove this unconditional stop.
PRINT N'SUPERSEDED: use docs/course-enrollment-policy.md; this historical design must not be applied.';
RETURN;

-- WAITING_APPROVAL: design only. Not mapped or queried by the current application.
-- Approved business rule: GPA >= 2.0/4 AND no outstanding course. No credit threshold.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @ApplyReviewedDraft bit = 0;
IF @ApplyReviewedDraft = 0
BEGIN
    PRINT N'DRAFT: requires schema/workflow approval and an independently authorized test database.';
    RETURN;
END;
IF DB_NAME() = N'DO_AN_TOT_NGHIEP' OR DB_NAME() NOT LIKE N'DO[_]AN[_]STAGE1[_]TEST[_]%'
    THROW 51000, 'Refusing the main database or any database not explicitly authorized for testing.', 1;
IF OBJECT_ID(N'dbo.ThesisAcademicVerifications', N'U') IS NOT NULL OR
   OBJECT_ID(N'dbo.ThesisAcademicVerificationEvents', N'U') IS NOT NULL
    THROW 51001, 'Existing objects will not be replaced.', 1;
BEGIN TRY
    BEGIN TRANSACTION;
    CREATE TABLE dbo.ThesisAcademicVerifications (
        VerificationId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ThesisAcademicVerifications PRIMARY KEY,
        StudentId int NOT NULL,
        ThesisRoundId int NOT NULL,
        Status varchar(12) NOT NULL, -- Unverified / Eligible / Ineligible
        HasOutstandingCourses bit NULL, -- NULL never means no outstanding course
        GpaAtVerification decimal(3,2) NULL,
        SourceReference nvarchar(300) NULL,
        SourceHash binary(32) NULL,
        EvidenceFileKey varchar(300) NULL, -- private storage only, not a public URL
        VerifiedByUserId int NULL,
        VerifiedAt datetime2 NULL,
        ValidUntil datetime2 NULL,
        Reason nvarchar(2000) NOT NULL,
        IsCurrent bit NOT NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT FK_ThesisAcademic_Student FOREIGN KEY (StudentId) REFERENCES dbo.Students(StudentId),
        CONSTRAINT FK_ThesisAcademic_Round FOREIGN KEY (ThesisRoundId) REFERENCES dbo.ThesisRounds(ThesisRoundId),
        CONSTRAINT FK_ThesisAcademic_Verifier FOREIGN KEY (VerifiedByUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_ThesisAcademic_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
        CONSTRAINT CK_ThesisAcademic_Gpa CHECK (GpaAtVerification IS NULL OR GpaAtVerification BETWEEN 0 AND 4),
        CONSTRAINT CK_ThesisAcademic_State CHECK (
            (Status = 'Unverified' AND VerifiedByUserId IS NULL AND VerifiedAt IS NULL AND ValidUntil IS NULL) OR
            (Status IN ('Eligible','Ineligible') AND SourceReference IS NOT NULL AND LEN(LTRIM(RTRIM(SourceReference))) > 0
             AND SourceHash IS NOT NULL AND VerifiedByUserId IS NOT NULL AND VerifiedAt IS NOT NULL
             AND ValidUntil IS NOT NULL AND ValidUntil > VerifiedAt
             AND HasOutstandingCourses IS NOT NULL AND GpaAtVerification IS NOT NULL
             AND ((Status = 'Eligible' AND HasOutstandingCourses = 0 AND GpaAtVerification >= 2.0) OR
                  (Status = 'Ineligible' AND (HasOutstandingCourses = 1 OR GpaAtVerification < 2.0)))))
    );
    CREATE UNIQUE INDEX UX_ThesisAcademic_Current ON dbo.ThesisAcademicVerifications(StudentId,ThesisRoundId) WHERE IsCurrent = 1;
    CREATE INDEX IX_ThesisAcademic_Review ON dbo.ThesisAcademicVerifications(ThesisRoundId,Status,IsCurrent);
    CREATE TABLE dbo.ThesisAcademicVerificationEvents (
        EventId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ThesisAcademicVerificationEvents PRIMARY KEY,
        VerificationId bigint NOT NULL,
        ActorUserId int NOT NULL,
        Action varchar(20) NOT NULL,
        At datetime2 NOT NULL,
        Reason nvarchar(2000) NOT NULL,
        BeforeSnapshot nvarchar(max) NULL,
        AfterSnapshot nvarchar(max) NOT NULL,
        OperationKey uniqueidentifier NOT NULL,
        CONSTRAINT FK_ThesisAcademicEvent_Verification FOREIGN KEY (VerificationId) REFERENCES dbo.ThesisAcademicVerifications(VerificationId),
        CONSTRAINT FK_ThesisAcademicEvent_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_ThesisAcademicEvent_Action CHECK (Action IN ('Requested','Confirmed','Rejected','Superseded','Revoked')),
        CONSTRAINT CK_ThesisAcademicEvent_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
        CONSTRAINT CK_ThesisAcademicEvent_Json CHECK ((BeforeSnapshot IS NULL OR ISJSON(BeforeSnapshot) = 1) AND ISJSON(AfterSnapshot) = 1),
        CONSTRAINT UX_ThesisAcademicEvent_Operation UNIQUE (OperationKey)
    );
    CREATE INDEX IX_ThesisAcademicEvent_History ON dbo.ThesisAcademicVerificationEvents(VerificationId,EventId);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
-- Pending approval: source authority, verifier authorization, evidence retention,
-- confirmation validity/cutoff, revocation and effect on existing approved groups.
-- Future service must re-evaluate CURRENT GPA and current evidence within the
-- same lock/transaction before official registration/approval. Preserve history;
-- do not UPDATE student GPA/credits here. No CASCADE deletion of academic history.
-- Enforce append-only events via reviewed DB permissions/trigger, not comments.
