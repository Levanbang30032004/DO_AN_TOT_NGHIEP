-- Additive Database First. No policy is activated and no historical score changes.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51500,'GV06 requires a protected deployment transaction.',1;
IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')
 THROW 51500,'Unapproved GV06 target.',1;
IF COL_LENGTH('dbo.Evaluations','EvidenceFileUrl') IS NOT NULL THROW 51500,'GV06 already or partially installed.',1;
ALTER TABLE dbo.Evaluations ADD EvidenceFileUrl nvarchar(500) NULL, SupersedesEvaluationId int NULL;
GO
ALTER TABLE dbo.Evaluations ADD CONSTRAINT FK_GV06_Evaluation_Previous FOREIGN KEY(SupersedesEvaluationId) REFERENCES dbo.Evaluations(EvaluationId),
 CONSTRAINT CK_GV06_Evaluation_Previous CHECK(SupersedesEvaluationId IS NULL OR SupersedesEvaluationId<EvaluationId);
CREATE UNIQUE INDEX UX_GV06_Evaluation_Previous ON dbo.Evaluations(SupersedesEvaluationId) WHERE SupersedesEvaluationId IS NOT NULL;
-- Preserve the original first-card uniqueness while allowing one immutable
-- successor per prior card. Other module indexes remain unchanged.
DROP INDEX UQ_Eval_Internship_ByEvaluator ON dbo.Evaluations;
CREATE UNIQUE INDEX UQ_Eval_Internship_ByEvaluator ON dbo.Evaluations(InternshipPlacementId,EvaluatorUserId,TemplateId,SupersedesEvaluationId)
 WHERE ([EvaluationTarget]='InternshipStudent');
