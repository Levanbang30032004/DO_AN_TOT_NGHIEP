-- SUPERSEDED 2026-11-28: owner replaced debt verification with GPA >= 2.0 and accepted course enrollment.
-- Historical text below is retained for traceability only. Do not remove this unconditional stop.
PRINT N'SUPERSEDED: use docs/course-enrollment-policy.md; this historical design must not be applied.';
RETURN;

-- WAITING_APPROVAL. Design only; not part of the current 30-table schema.
-- SUPERSEDED FOR THESIS (owner decision 27/11/2026): GPA >= 2.0 AND verified no
-- outstanding courses. Never use MinimumCredits for thesis. This historical draft
-- requires redesign for Internship only before any review/application. See the
-- separate 20261127_ThesisAcademicVerifications_DRAFT.sql; neither draft is applied.
-- Do not execute against the main database. No official threshold is supplied.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @ApplyReviewedDraft bit = 0;
IF @ApplyReviewedDraft = 0
BEGIN
    PRINT N'DRAFT: requires policy approval and a separately authorized empty-schema-compatible test database.';
    RETURN;
END;
IF DB_NAME() = N'DO_AN_TOT_NGHIEP' OR DB_NAME() NOT LIKE N'DO[_]AN[_]STAGE1[_]TEST[_]%'
    THROW 51000, 'Refusing any database other than an authorized named test database.', 1;
IF OBJECT_ID(N'dbo.AcademicEligibilityRules', N'U') IS NOT NULL
    THROW 51001, 'Draft table already exists; no automatic replacement is allowed.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    CREATE TABLE dbo.AcademicEligibilityRules (
        RuleId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcademicEligibilityRules PRIMARY KEY,
        Module varchar(10) NOT NULL,
        InternshipRoundId int NULL,
        ThesisRoundId int NULL,
        RuleVersion int NOT NULL,
        MinimumGpa decimal(3,2) NOT NULL,
        MinimumCredits int NOT NULL,
        SourceDocumentReference nvarchar(300) NOT NULL,
        ApprovedByUserId int NOT NULL,
        ApprovedAt datetime2 NOT NULL,
        EffectiveFrom datetime2 NOT NULL,
        IsCurrent bit NOT NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT FK_AcademicRule_InternshipRound FOREIGN KEY (InternshipRoundId) REFERENCES dbo.InternshipRounds(InternshipRoundId),
        CONSTRAINT FK_AcademicRule_ThesisRound FOREIGN KEY (ThesisRoundId) REFERENCES dbo.ThesisRounds(ThesisRoundId),
        CONSTRAINT FK_AcademicRule_Approver FOREIGN KEY (ApprovedByUserId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_AcademicRule_Target CHECK (
            (Module = 'Internship' AND InternshipRoundId IS NOT NULL AND ThesisRoundId IS NULL) OR
            (Module = 'Thesis' AND ThesisRoundId IS NOT NULL AND InternshipRoundId IS NULL)),
        CONSTRAINT CK_AcademicRule_Values CHECK (MinimumGpa BETWEEN 0 AND 4 AND MinimumCredits >= 0 AND RuleVersion > 0),
        CONSTRAINT CK_AcademicRule_Source CHECK (LEN(LTRIM(RTRIM(SourceDocumentReference))) > 0)
    );
    CREATE UNIQUE INDEX UX_AcademicRule_InternshipVersion ON dbo.AcademicEligibilityRules(InternshipRoundId, RuleVersion)
        WHERE InternshipRoundId IS NOT NULL;
    CREATE UNIQUE INDEX UX_AcademicRule_ThesisVersion ON dbo.AcademicEligibilityRules(ThesisRoundId, RuleVersion)
        WHERE ThesisRoundId IS NOT NULL;
    CREATE UNIQUE INDEX UX_AcademicRule_CurrentInternship ON dbo.AcademicEligibilityRules(InternshipRoundId)
        WHERE IsCurrent = 1 AND InternshipRoundId IS NOT NULL;
    CREATE UNIQUE INDEX UX_AcademicRule_CurrentThesis ON dbo.AcademicEligibilityRules(ThesisRoundId)
        WHERE IsCurrent = 1 AND ThesisRoundId IS NOT NULL;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
-- Application must authorize the approver, preserve historical rule values and
-- audit supersession in the same transaction. Foreign keys do not enforce roles.
-- No INSERT, UPDATE, migration, scaffold or official policy is included.
