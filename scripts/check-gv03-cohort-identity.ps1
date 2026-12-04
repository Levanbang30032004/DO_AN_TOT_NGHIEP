[CmdletBinding()]
param([switch]$Authorized)
$ErrorActionPreference='Stop'
if(!$Authorized){throw 'Owner approval is required.'}
. (Join-Path $PSScriptRoot 'gv03-cohort-fix-common.ps1')
$root=Split-Path $PSScriptRoot -Parent
$ram=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
if($ram -lt 1.2){throw ('RAM guard: '+[math]::Round($ram,2)+' GiB')}
Assert-FreeSpace $root 1GB;Assert-FreeSpace $env:SystemDrive 1GB
$ctx=New-DeploymentContext $root 'DO_AN_STAGE1_TEST_STAGE3_20261128'
$c=Open-DeploymentConnection $ctx $ctx.Database
$path=Join-Path $root 'database/deployment/20261203_GV03_CohortIdentity.sql'
$sql=[IO.File]::ReadAllText($path)
$oldFingerprint='487961B99085EC9915C8C5B547D91B3E5832C4903338C4E81EA034B7941CB3CE'
$results=[Collections.Generic.List[object]]::new()
$tx=$null
try {
 if((Get-SchemaFingerprint $c) -cne $oldFingerprint){throw 'Unexpected shared schema; do not reset or initialize.'}
 if((Get-OtherSessionCount $c) -ne 0){throw 'Shared test database has another session; do not interrupt it.'}
 $original=[string](Invoke-DeploymentScalar $c "SELECT OBJECT_DEFINITION(OBJECT_ID('dbo.TR_GV03_Assignments'))")
 $oldPredicate='c.CohortYear<>co.CohortCode'
 $newPredicate='NOT EXISTS(SELECT 1 FROM dbo.TrainingProgramVersions studentProgram WHERE studentProgram.ProgramVersionId=s.TrainingProgramVersionId AND studentProgram.CohortId=pv.CohortId)'
 $proposed=[regex]::Split($sql,'(?m)^GO\s*$')[-1].Trim()
 $normalized=[regex]::Replace($original.Trim(),'^CREATE\s+TRIGGER','ALTER TRIGGER',[Text.RegularExpressions.RegexOptions]::IgnoreCase).Replace($oldPredicate,$newPredicate)
 if(([regex]::Matches($original,[regex]::Escape($oldPredicate))).Count -ne 1 -or $normalized -cne $proposed){throw 'SQL must change exactly the approved predicate in the existing trigger.'}
 $before=Get-CohortFixSnapshot $c
 # Reuse an unassigned synthetic fixture. No new accounts, classes, rounds, mappings or enrollments.
 $fixture=Invoke-DeploymentTable $c @'
SELECT TOP(1) e.EnrollmentId,e.StudentId,e.InternshipRoundId,c.ClassId,pv.ProgramVersionId,q.QuotaId,q.LecturerId,
 (SELECT TOP(1) ur.UserId FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId JOIN dbo.Users au ON au.UserId=ur.UserId WHERE r.RoleCode='Admin' AND au.IsActive=1 ORDER BY ur.UserId) AS AdminId,
 (SELECT TOP(1) ProgramVersionId FROM dbo.TrainingProgramVersions WHERE ProgramVersionId<>pv.ProgramVersionId ORDER BY ProgramVersionId) AS OtherProgramId,
 (SELECT COUNT(*) FROM dbo.CourseEnrollments a WHERE a.InternshipRoundId=e.InternshipRoundId AND a.SupervisorLecturerId=q.LecturerId AND a.RegistrationStatus='Enrolled') AS ExistingLoad
FROM dbo.CourseEnrollments e JOIN dbo.Students s ON s.StudentId=e.StudentId JOIN dbo.Users u ON u.UserId=s.StudentId
JOIN dbo.Classes c ON c.ClassId=s.ClassId JOIN dbo.Majors m ON m.MajorId=c.MajorId
JOIN dbo.RoundTrainingScopes sc ON sc.ScopeId=e.ScopeId JOIN dbo.TrainingProgramVersions pv ON pv.ProgramVersionId=sc.ProgramVersionId
JOIN dbo.TrainingCohorts co ON co.CohortId=pv.CohortId JOIN dbo.InternshipRounds ir ON ir.InternshipRoundId=e.InternshipRoundId
JOIN dbo.RoundLecturerQuotas q ON q.InternshipRoundId=ir.InternshipRoundId JOIN dbo.Lecturers l ON l.LecturerId=q.LecturerId JOIN dbo.Users lu ON lu.UserId=l.LecturerId
WHERE e.SupervisorLecturerId IS NULL AND e.RegistrationStatus='Enrolled' AND s.Gpa BETWEEN 2 AND 4
AND c.ClassName LIKE 'GV3%' AND s.TrainingProgramVersionId=pv.ProgramVersionId AND pv.Status='Approved' AND co.IsActive=1
AND pv.MajorId=c.MajorId AND u.IsActive=1 AND lu.IsActive=1 AND l.DepartmentId=m.DepartmentId AND m.DepartmentId=ir.DepartmentId
AND ir.Status IN('Open','InProgress') AND q.StudentLimit>(SELECT COUNT(*) FROM dbo.CourseEnrollments a WHERE a.InternshipRoundId=e.InternshipRoundId AND a.SupervisorLecturerId=q.LecturerId AND a.RegistrationStatus='Enrolled')
AND NOT EXISTS(SELECT 1 FROM dbo.InternshipPlacements p WHERE p.StudentId=s.StudentId AND p.InternshipRoundId=ir.InternshipRoundId)
ORDER BY e.EnrollmentId DESC,q.LecturerId
'@
 if($fixture.Rows.Count -ne 1){throw 'No suitable existing synthetic fixture; preserve data and inspect instead of seeding.'}
 $f=$fixture.Rows[0]
 foreach($name in 'EnrollmentId','StudentId','InternshipRoundId','ClassId','ProgramVersionId','QuotaId','LecturerId','AdminId','OtherProgramId','ExistingLoad'){
  if($f[$name] -is [DBNull]){throw ('Fixture lacks '+$name)}
 }
 function RunSql([string]$text){$cmd=$c.CreateCommand();$cmd.Transaction=$script:caseTx;$cmd.CommandText=$text;$cmd.CommandTimeout=30;try{return $cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}}
 $assign="UPDATE dbo.CourseEnrollments SET SupervisorLecturerId=$($f.LecturerId),AssignedByUserId=$($f.AdminId),AssignedAt=SYSUTCDATETIME(),AssignmentSource='Manual',AssignmentReason=N'Synthetic cohort identity check; rolled back',AssignmentReference=N'TEST ONLY 20261203' WHERE EnrollmentId=$($f.EnrollmentId);"
 $cases=@(
  @{Name='Old trigger reproduces class label versus cohort code rejection';Patch=$false;Setup='';Error=51205},
  @{Name='Mapped program accepts a different human-readable class cohort label';Patch=$true;Setup='';Error=0},
  @{Name='Missing program mapping remains blocked';Patch=$true;Setup="UPDATE dbo.Students SET TrainingProgramVersionId=NULL WHERE StudentId=$($f.StudentId);";Error=51205},
  @{Name='Different program version remains blocked by the training mapping guard';Patch=$true;Setup="UPDATE dbo.Students SET TrainingProgramVersionId=$($f.OtherProgramId) WHERE StudentId=$($f.StudentId);";Error=51117},
  @{Name='Missing GPA remains blocked';Patch=$true;Setup="UPDATE dbo.Students SET Gpa=NULL WHERE StudentId=$($f.StudentId);";Error=51205},
  @{Name='GPA below 2 remains blocked';Patch=$true;Setup="UPDATE dbo.Students SET Gpa=1.99 WHERE StudentId=$($f.StudentId);";Error=51205},
  @{Name='Inactive student remains blocked';Patch=$true;Setup="UPDATE dbo.Users SET IsActive=0 WHERE UserId=$($f.StudentId);";Error=51205},
  @{Name='Inactive lecturer remains blocked';Patch=$true;Setup="UPDATE dbo.Users SET IsActive=0 WHERE UserId=$($f.LecturerId);";Error=51205},
  @{Name='Full student quota remains blocked';Patch=$true;Setup="UPDATE dbo.RoundLecturerQuotas SET StudentLimit=$($f.ExistingLoad) WHERE QuotaId=$($f.QuotaId);";Error=51206},
  @{Name='Future assignment timestamp remains blocked';Patch=$true;Setup='';Error=51205;Future=$true},
  @{Name='Official assignment cannot be silently removed';Patch=$true;Setup='';Error=51204;Remove=$true}
 )
 $afterFingerprint=$null
 foreach($case in $cases){
  $script:caseTx=$c.BeginTransaction([Data.IsolationLevel]::Serializable)
  $observed=0
  try {
   if($case.Patch){
    RunSql "EXEC sys.sp_set_session_context @key=N'GV03_CohortFixApproved',@value=1;"|Out-Null
    foreach($batch in [regex]::Split($sql,'(?m)^GO\s*$')){if($batch.Trim()){RunSql $batch|Out-Null}}
   }
   RunSql "UPDATE dbo.Classes SET CohortYear=N'LABEL_DIFF_CHECK' WHERE ClassId=$($f.ClassId);"|Out-Null
   if($case.Setup){RunSql $case.Setup|Out-Null}
   $statement=if($case['Future']){$assign.Replace('AssignedAt=SYSUTCDATETIME()','AssignedAt=DATEADD(day,1,SYSUTCDATETIME())')}else{$assign}
   RunSql $statement|Out-Null
   if($case['Remove']){RunSql "UPDATE dbo.CourseEnrollments SET SupervisorLecturerId=NULL,AssignedByUserId=NULL,AssignedAt=NULL,AssignmentSource=NULL,AssignmentReason=NULL,AssignmentReference=NULL WHERE EnrollmentId=$($f.EnrollmentId);"|Out-Null}
   if($case.Patch -and !$afterFingerprint){
    $cmd=$c.CreateCommand();$cmd.Transaction=$script:caseTx;$cmd.CommandText=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'));try{$afterFingerprint=[string]$cmd.ExecuteScalar()}finally{$cmd.Dispose()}
   }
  }catch{
   $errorObject=$_.Exception;while($errorObject.InnerException){$errorObject=$errorObject.InnerException}
   if($errorObject -isnot [System.Data.SqlClient.SqlException]){throw}
   $observed=$errorObject.Number
  }finally{
   $script:caseTx.Rollback();$script:caseTx.Dispose();$script:caseTx=$null
  }
  if($observed -ne $case.Error){throw ('FAIL '+$case.Name+': expected '+$case.Error+', observed '+$observed)}
  $results.Add(@{Name=$case.Name;Expected=$case.Error;Observed=$observed})
  Write-Output ('PASS '+$case.Name)
 }
 Assert-DataSnapshot $before (Get-CohortFixSnapshot $c) 'Shared synthetic rows must be unchanged after checks'
 if((Get-SchemaFingerprint $c) -cne $oldFingerprint){throw 'Shared schema was not restored by transaction rollback.'}
 $out=Join-Path $root '.qa/test-results/cohort-fix-20261203';[void][IO.Directory]::CreateDirectory($out)
 @{Kind='GV03CohortIdentityChecks';SqlHash=(Get-FileHash -LiteralPath $path).Hash;Before=$oldFingerprint;After=$afterFingerprint;Passed=$results.Count;Failed=0;Skipped=0;Checks=@($results.ToArray());AllExistingTablesPreserved=$true;PreservedTables=$before.Count;SharedDdlRolledBack=$true;Database=$ctx.Database;At=[DateTimeOffset]::UtcNow.ToString('o')}|ConvertTo-Json -Depth 7|Set-Content -LiteralPath (Join-Path $out 'shared-checks.json') -Encoding UTF8
 Write-Output ('Passed: '+$results.Count+', Failed: 0, Skipped: 0; shared rows and schema preserved.')
}finally{$c.Dispose()}
