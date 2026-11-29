-- Database First GV05: existing diaries need optional evidence, explicit
-- correction requests and concurrency. No new table or business fixture.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51400,'GV05 requires the protected deployment transaction.',1;
IF DB_NAME() NOT IN ('DO_AN_TOT_NGHIEP','DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129')
 THROW 51400,'Unapproved GV05 database.',1;
IF COL_LENGTH('dbo.InternshipDiaries','EvidenceFileUrl') IS NOT NULL THROW 51400,'GV05 already or partially installed.',1;
ALTER TABLE dbo.InternshipDiaries ADD EvidenceFileUrl nvarchar(500) NULL,
 EnterpriseRevisionRequired bit NOT NULL CONSTRAINT DF_GV05_DiaryEnterpriseRevision DEFAULT(0),
 LecturerRevisionRequired bit NOT NULL CONSTRAINT DF_GV05_DiaryLecturerRevision DEFAULT(0),
 RowVersion rowversion NOT NULL;
