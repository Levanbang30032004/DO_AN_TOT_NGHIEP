param([Parameter(Mandatory=$true)]$Connection)
$ErrorActionPreference='Stop'
if ($Connection.Database -notmatch '^DO_AN_STAGE1_TEST_[A-Z0-9_]+$') { throw 'Native target refused.' }
$passed=0
$fixture=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'fixture.sql'))
function Case([string]$Name,[string]$Sql,[int[]]$Errors=@(0)) {
    $setup=$Connection.CreateCommand(); $setup.CommandText=$fixture
    $reader=$setup.ExecuteReader(); $values=@{}; try { if (!$reader.Read()) { throw 'Fixture did not return identifiers.' }; for($i=0;$i -lt $reader.FieldCount;$i++) { $values[$reader.GetName($i)]=$reader.GetInt32($i) } } finally { $reader.Dispose(); $setup.Dispose() }
    $cmd=$Connection.CreateCommand(); $cmd.CommandText=$Sql; $cmd.CommandTimeout=10
    foreach($key in $values.Keys) { [void]$cmd.Parameters.AddWithValue('@'+$key,$values[$key]) }
    try {
        try { [void]$cmd.ExecuteNonQuery(); if (0 -notin $Errors) { throw ('Expected SQL rejection: '+$Name) } }
        catch [System.Data.SqlClient.SqlException] { if ($_.Exception.Number -notin $Errors) { throw }; }
        $script:passed++; Write-Output ('PASS native: '+$Name)
    } finally { $cmd.Dispose(); $rollback=$Connection.CreateCommand(); $rollback.CommandText='IF @@TRANCOUNT>0 ROLLBACK TRANSACTION'; [void]$rollback.ExecuteNonQuery(); $rollback.Dispose() }
}
$enroll="INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus) VALUES(@S1,@SC,@B,@R,'Enrolled');"
Case 'valid multi-row enrollment retains below-GPA student' "INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus) VALUES(@S1,@SC,@B,@R,'Enrolled'),(@S2,@SC,@B,@R,'Enrolled'); IF (SELECT COUNT(*) FROM dbo.CourseEnrollments WHERE BatchId=@B)<>2 THROW 51299,'Count',1;"
Case 'computed credits decimal exact' "IF (SELECT TotalCredits FROM dbo.TrainingProgramVersions WHERE ProgramVersionId=@P)<>10.00 THROW 51299,'Credits',1;"
Case 'identity and rowversion generated' "IF NOT EXISTS(SELECT 1 FROM dbo.TrainingCohorts WHERE CohortId=@K AND DATALENGTH(RowVersion)=8) THROW 51299,'Rowversion',1;"
Case 'foreign key rejects missing student' ($enroll.Replace('@S1','2147483647')) @(547)
Case 'XOR rejects two modules' "INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,ThesisRoundId,RegistrationStatus) VALUES(@S1,@SC,@B,@R,@TR,'Enrolled');" @(547)
Case 'XOR rejects absent module' "INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,RegistrationStatus) VALUES(@S1,@SC,@B,'Enrolled');" @(547)
Case 'scope round composite FK' ($enroll.Replace('@R,','@R2,')) @(547)
Case 'batch scope composite FK' ($enroll.Replace('@SC,','@SCT,')) @(547)
Case 'status CHECK' ($enroll.Replace("'Enrolled'","'Pending'")) @(547)
Case 'student round unique' ($enroll+$enroll) @(2601,2627)
Case 'withdrawn still occupies unique student round' ($enroll+"UPDATE dbo.CourseEnrollments SET RegistrationStatus='Withdrawn' WHERE StudentId=@S1;"+$enroll) @(2601,2627)
Case 'cannot silently reactivate' ($enroll+"UPDATE dbo.CourseEnrollments SET RegistrationStatus='Withdrawn' WHERE StudentId=@S1; UPDATE dbo.CourseEnrollments SET RegistrationStatus='Enrolled' WHERE StudentId=@S1;") @(51121)
Case 'cannot delete history' ($enroll+'DELETE dbo.CourseEnrollments WHERE StudentId=@S1;') @(51120)
Case 'enrollment source immutable' ($enroll+'UPDATE dbo.CourseEnrollments SET StudentId=@S2 WHERE StudentId=@S1;') @(51121)
Case 'program approved credits immutable multirow' 'UPDATE dbo.TrainingProgramVersions SET InternshipCredits=4 WHERE ProgramVersionId IN(@P,@P2);' @(51110)
Case 'program identity immutable' 'UPDATE dbo.TrainingProgramVersions SET CohortId=2147483647 WHERE ProgramVersionId=@P;' @(547,51110)
Case 'approved program cannot delete' 'DELETE dbo.TrainingProgramVersions WHERE ProgramVersionId=@P;' @(547,51110)
Case 'cannot create directly approved' "INSERT dbo.TrainingProgramVersions(CohortId,MajorId,ProgramCode,ProgramName,VersionNumber,InternshipCredits,ThesisCredits,Status,CreatedByUserId,SourceReference,ApprovedByUserId,ApprovedAt) VALUES(@K,@M,'DIRECT','Invalid direct',1,3,7,'Approved',@A,'Synthetic',@A,SYSUTCDATETIME());" @(51123)
Case 'draft cannot retire directly' "UPDATE dbo.TrainingProgramVersions SET Status='Retired',SourceReference='Synthetic',ApprovedByUserId=@A,ApprovedAt=SYSUTCDATETIME() WHERE ProgramVersionId=@P2;" @(51123)
Case 'retired program cannot reopen' "UPDATE dbo.TrainingProgramVersions SET Status='Retired' WHERE ProgramVersionId=@P; UPDATE dbo.TrainingProgramVersions SET Status='Approved' WHERE ProgramVersionId=@P;" @(51111)
Case 'approval requires active cohort' "UPDATE dbo.TrainingCohorts SET IsActive=0 WHERE CohortId=@K; UPDATE dbo.TrainingProgramVersions SET Status='Approved',SourceReference='Synthetic',ApprovedByUserId=@A,ApprovedAt=SYSUTCDATETIME() WHERE ProgramVersionId=@P2;" @(51112)
Case 'program unique version' "UPDATE dbo.TrainingProgramVersions SET VersionNumber=1 WHERE ProgramVersionId=@P2;" @(2601,2627)
Case 'negative credits CHECK' 'UPDATE dbo.TrainingProgramVersions SET InternshipCredits=-1 WHERE ProgramVersionId=@P2;' @(547)
Case 'decimal overflow' 'UPDATE dbo.TrainingProgramVersions SET InternshipCredits=1000 WHERE ProgramVersionId=@P2;' @(8115)
Case 'cohort code history' "UPDATE dbo.TrainingCohorts SET CohortCode=CohortCode+'X' WHERE CohortId=@K;" @(51124)
Case 'approved scope immutable' "UPDATE dbo.RoundTrainingScopes SET SourceReference='Changed' WHERE ScopeId=@SC;" @(51113)
Case 'scope cannot delete' 'DELETE dbo.RoundTrainingScopes WHERE ScopeId=@SC;' @(547,51113)
Case 'unapproved program scope rejected' "INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt) VALUES(@P2,@R,'Synthetic',@A,SYSUTCDATETIME());" @(51114)
Case 'scope unique round program' "INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt) VALUES(@P,@R,'Synthetic',@A,SYSUTCDATETIME());" @(2601,2627)
Case 'parent internship department guarded' 'UPDATE dbo.InternshipRounds SET DepartmentId=@D2 WHERE InternshipRoundId IN(@R,@R2);' @(51115)
Case 'parent thesis department guarded' 'UPDATE dbo.ThesisRounds SET DepartmentId=@D2 WHERE ThesisRoundId=@TR;' @(51115)
Case 'parent major department guarded' 'UPDATE dbo.Majors SET DepartmentId=@D2 WHERE MajorId=@M;' @(51116)
Case 'parent class major guarded' 'UPDATE dbo.Classes SET MajorId=@M2 WHERE ClassId=@C;' @(51118)
Case 'student class mapping guarded multirow' 'UPDATE dbo.Students SET ClassId=@C2 WHERE StudentId IN(@S1,@S2);' @(51117)
Case 'draft student mapping rejected' 'UPDATE dbo.Students SET TrainingProgramVersionId=@P2 WHERE StudentId=@S1;' @(51117)
Case 'inactive account enrollment rejected' ('UPDATE dbo.Users SET IsActive=0 WHERE UserId=@S1;'+$enroll) @(51122)
Case 'missing Student role rejected' ('DELETE dbo.UserRoles WHERE UserId=@S1;'+$enroll) @(51122)
Case 'missing authoritative mapping rejected' ('UPDATE dbo.Students SET TrainingProgramVersionId=NULL WHERE StudentId=@S1;'+$enroll) @(51122)
Case 'batch cannot update' "UPDATE dbo.CourseEnrollmentBatches SET SourceReference='Changed' WHERE BatchId=@B;" @(51119)
Case 'batch cannot delete' 'DELETE dbo.CourseEnrollmentBatches WHERE BatchId=@B;' @(51119)
Case 'batch cannot forge creation transaction' "INSERT dbo.CourseEnrollmentBatches(CreationTransactionId,ScopeId,InputKind,SourceReference,SourceHash,ConfirmationKey,ReferenceFingerprint,ReceivedByUserId,ReceivedAt,ConfirmedByUserId,ConfirmedAt) VALUES(-1,@SC,'Manual','Synthetic',CRYPT_GEN_RANDOM(32),NEWID(),CRYPT_GEN_RANDOM(32),@A,SYSUTCDATETIME(),@A,DATEADD(second,1,SYSUTCDATETIME()));" @(51125)
Case 'unrelated old workflow fields remain writable' "UPDATE dbo.Students SET GPA=2.50,AccumulatedCredits=0 WHERE StudentId IN(@S1,@S2); UPDATE dbo.Classes SET ClassName=ClassName+'X' WHERE ClassId=@C; UPDATE dbo.Majors SET MajorName=N'Updated label' WHERE MajorId=@M; UPDATE dbo.InternshipRounds SET RoundName=N'Updated round' WHERE InternshipRoundId=@R; UPDATE dbo.ThesisRounds SET RoundName=N'Updated round' WHERE ThesisRoundId=@TR;"
Case 'legacy GPA lower bound CHECK' 'UPDATE dbo.Students SET GPA=-0.01 WHERE StudentId=@S1;' @(547)
Case 'legacy GPA upper bound CHECK' 'UPDATE dbo.Students SET GPA=4.01 WHERE StudentId=@S1;' @(547)
Case 'valid exact GPA boundaries preserved' 'UPDATE dbo.Students SET GPA=0 WHERE StudentId=@S1; UPDATE dbo.Students SET GPA=4 WHERE StudentId=@S2;'
Case 'multirow cohort history guard' "UPDATE dbo.TrainingCohorts SET CohortCode=CohortCode+'X';" @(51124)
Case 'multirow scope approval is atomic' "INSERT dbo.RoundTrainingScopes(ProgramVersionId,InternshipRoundId,SourceReference,ApprovedByUserId,ApprovedAt) VALUES(@P,@R2,'Synthetic',@A,SYSUTCDATETIME()),(@P2,@R2,'Synthetic',@A,SYSUTCDATETIME());" @(51114)
Case 'multirow scope edit rejected' "UPDATE dbo.RoundTrainingScopes SET SourceReference='Changed' WHERE ScopeId IN(@SC,@SCT);" @(51113)
Case 'multirow major move guarded' 'UPDATE dbo.Majors SET DepartmentId=@D2 WHERE MajorId IN(@M,@M2);' @(51116)
Case 'multirow class move guarded' 'UPDATE dbo.Classes SET MajorId=@M2 WHERE ClassId IN(@C,@C2);' @(51118)
Case 'multirow enrollment cannot hide inactive member' "UPDATE dbo.Users SET IsActive=0 WHERE UserId=@S2; INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus) VALUES(@S1,@SC,@B,@R,'Enrolled'),(@S2,@SC,@B,@R,'Enrolled');" @(51122)
Case 'multirow enrollment history cannot delete' "INSERT dbo.CourseEnrollments(StudentId,ScopeId,BatchId,InternshipRoundId,RegistrationStatus) VALUES(@S1,@SC,@B,@R,'Enrolled'),(@S2,@SC,@B,@R,'Enrolled'); DELETE dbo.CourseEnrollments WHERE BatchId=@B;" @(51120)
Case 'batch from committed transaction cannot receive later enrollments' ('COMMIT TRANSACTION; BEGIN TRANSACTION;'+$enroll) @(51126)
Write-Output ('Native schema assertions: Passed: '+$passed+', Failed: 0, Skipped: 0')
