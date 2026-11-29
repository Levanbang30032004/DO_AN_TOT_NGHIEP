# Default: read-only checks against the existing shared test DB. No new resources.
# The historical isolated harness requires separate owner authorization and both opt-ins.
[CmdletBinding()]
param([string]$ArtifactDirectory,[switch]$AllowTestDatabaseWrites,[switch]$AllowIsolatedSyntheticDatabases)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
. (Join-Path $root 'scripts/stage3-deployment-common.ps1')
$passed=0
function Check([bool]$Condition,[string]$Label) {
    if (!$Condition) { throw ('FAIL: '+$Label) }
    $script:passed++; Write-Output ('PASS: '+$Label)
}
function Reject([scriptblock]$Action,[string]$Pattern,[string]$Label) {
    $rejected=$false
    try { & $Action | Out-Null } catch { if ($_.Exception.Message -notmatch $Pattern) { throw }; $rejected=$true }
    Check $rejected $Label
}
if (!$AllowIsolatedSyntheticDatabases) {
    $context=New-DeploymentContext $root 'DO_AN_STAGE1_TEST_STAGE3_20261128'
    $connection=Open-DeploymentConnection $context $context.Database
    try {
        Check ((Get-SchemaFingerprint $connection) -ceq $script:DeployedFingerprint) 'Shared test database matches verified Stage 3 metadata'
        Check ((Invoke-DeploymentScalar $connection 'SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0') -eq 35) 'Shared test database has 35 tables'
        Check ((Invoke-DeploymentScalar $connection 'SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1') -eq 10) 'Shared test database has 10 triggers'
    } finally { $connection.Dispose() }
    Reject { Assert-DeploymentAuthorization Apply @{Database='DO_AN_TOT_NGHIEP'} @{MaintenanceConfirmed=$true} } 'separate owner approval' 'Main Apply has no implicit authorization'
    Reject { Assert-DeploymentAuthorization Backup $context @{} } 'AllowBackup' 'Backup opt-in required'
    Reject { Assert-DeploymentAuthorization Rehearse $context @{} } 'AllowRehearsal' 'Rehearsal opt-in required'
    Reject { Assert-Confirmation Backup $context 'server' 'BACKUP|wrong|db' '' } 'confirmation' 'Wrong server confirmation refused'
    Reject { New-DeploymentContext $root 'OtherDatabase' } 'Unexpected SQL target' 'Unapproved target refused'
    Reject { Assert-DataSnapshot @(@{Table='Users';Rows=1;Digest='A'}) @(@{Table='Users';Rows=1;Digest='B'}) 'Changed' } 'aggregate differs' 'Equal row counts cannot hide changed data'
    Reject { Assert-DataSnapshot @(@{Table='Users';Rows=1;Digest='A'}) @() 'Changed' } 'table count' 'Missing legacy table detected'
    $storage=Get-DeploymentStorage $root
    Check (@($storage | Where-Object { $_.Label -ceq 'Keys' -and $_.Exists }).Count -eq 1) 'Storage enumeration retains the actual DataProtection key directory'
    Reject { Assert-FreeSpace $root ([long]::MaxValue) } 'Insufficient free' 'Disk reserve fails closed'
    Assert-FreeSpace $root 0
    Check $true 'Current output volume meets the 20 GiB reserve'
    Check ((Get-ExpectedDeployedFingerprint $script:BaselineFingerprint) -ceq $script:DeployedFingerprint) 'Clean metadata variant remains exact'
    Check ((Get-ExpectedDeployedFingerprint $script:MainBaselineFingerprint) -ceq $script:MainDeployedFingerprint) 'Reviewed main variant maps to the precomputed deployed fingerprint'
    Reject { Get-ExpectedDeployedFingerprint ('0'*64) } 'metadata mismatch' 'Unreviewed metadata remains rejected'
    Write-Output ('Passed: '+$passed+', Failed: 0. Read-only shared database checks; no database, fixture, backup or build output created.')
    return
}
if (!$AllowTestDatabaseWrites -or !$ArtifactDirectory) { throw 'Historical isolated harness needs separately authorized new synthetic databases, AllowTestDatabaseWrites and an explicit protected artifact directory.' }
$tag=[guid]::NewGuid().ToString('N').Substring(0,10).ToUpperInvariant()
$database='DO_AN_STAGE1_TEST_DEPLOY_TOOL_20261129_'+$tag
$restore='DO_AN_STAGE1_TEST_RESTORE_TOOL_20261129_'+$tag
$context=New-DeploymentContext $root $database
Reject { Assert-DeploymentAuthorization Apply @{Database='DO_AN_TOT_NGHIEP'} @{MaintenanceConfirmed=$true} } 'separate owner approval' 'Main Apply has no implicit authorization'
Reject { Assert-DeploymentAuthorization Backup $context @{} } 'AllowBackup' 'Backup opt-in required'
Reject { Assert-DeploymentAuthorization Rehearse $context @{} } 'AllowRehearsal' 'Rehearsal opt-in required'
Reject { Assert-DeploymentAuthorization Apply $context @{MaintenanceConfirmed=$true} } 'AllowTestDatabaseWrites' 'Synthetic Apply opt-in required'
Reject { Assert-Confirmation Backup $context 'server' 'BACKUP|wrong|db' '' } 'confirmation' 'Wrong server confirmation refused'
Reject { New-DeploymentContext $root 'OtherDatabase' } 'Unexpected SQL target' 'Unapproved target refused'
Reject { Assert-FreeSpace $ArtifactDirectory ([long]::MaxValue) } 'Insufficient free' 'Low disk space fails before backup'
Reject { Assert-DataSnapshot @(@{Table='Users';Rows=1;Digest='A'}) @(@{Table='Users';Rows=1;Digest='B'}) 'Changed' } 'aggregate differs' 'Content changes detected even with equal row counts'
Reject { Assert-DataSnapshot @(@{Table='Users';Rows=1;Digest='A'}) @() 'Changed' } 'table count' 'Missing legacy table detected'
$master=Open-DeploymentConnection $context 'master'
try { $service=Get-DeploymentServiceAccount $master; $server=(Get-DeploymentIdentity $master).Server } finally { $master.Dispose() }
$run=New-ProtectedDirectory $ArtifactDirectory ('synthetic-tool-'+$tag) $service
$storage=Join-Path $run 'synthetic-storage'; [void][IO.Directory]::CreateDirectory($storage)
[IO.File]::WriteAllText((Join-Path $storage 'synthetic.txt'),'SYNTHETIC deployment fixture only')
Check (Get-Acl -LiteralPath $run).AreAccessRulesProtected 'Artifact directory has protected ACL'
Reject { New-ProtectedDirectory $ArtifactDirectory ('synthetic-tool-'+$tag) $service } 'already exists' 'Existing artifact directory refused'
$copied=Copy-DeploymentStorage @(@{Label='Synthetic';Path=$storage;Exists=$true}) (Join-Path $run 'copy-check')
Assert-StorageSnapshot $copied
[IO.File]::WriteAllText((Join-Path $copied[0].Target 'synthetic.txt'),'CHANGED fixture')
Reject { Assert-StorageSnapshot $copied } 'key mismatch' 'Private-file content mismatch detected'
& (Join-Path $root 'scripts/stage3-sql.ps1') -Mode Initialize -Database $database -AllowTestDatabaseWrites
[System.Data.SqlClient.SqlConnection]::ClearAllPools()
$connection=Open-DeploymentConnection $context $database
try {
    Check ((Get-SchemaFingerprint $connection) -ceq $script:BaselineFingerprint) 'New synthetic database matches approved baseline'
    $fixture=@'
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.Departments(DepartmentCode,DepartmentName) VALUES('SYNTH','Synthetic department');
INSERT dbo.Majors(DepartmentId,MajorCode,MajorName) VALUES(1,'SYNTH','Synthetic major');
INSERT dbo.Classes(MajorId,ClassName,CohortYear) VALUES(1,'SYNTH','TEST');
INSERT dbo.Users(Email,PasswordHash,FullName) VALUES('synthetic@example.invalid','NOT_A_REAL_PASSWORD_HASH','Synthetic student');
INSERT dbo.Roles(RoleCode,RoleName) VALUES('Student','Synthetic Student');
INSERT dbo.UserRoles(UserId,RoleId) VALUES(1,1);
INSERT dbo.Students(StudentId,StudentCode,ClassId,GPA,AccumulatedCredits) VALUES(1,'SYNTHETIC',1,3.25,100);
COMMIT;
'@
    Invoke-DeploymentScalar $connection $fixture | Out-Null
    $before=Get-DataSnapshot $connection
} finally { $connection.Dispose() }
$launcher=Join-Path $root 'scripts/deploy-stage3-main.ps1'
& $launcher -Mode Backup -Database $database -AllowBackup -AllowTestDatabaseWrites -MaintenanceConfirmed -Confirmation ('BACKUP|'+$server+'|'+$database) -BackupDirectory $run -SyntheticStorageDirectory $storage
$backup=@(Get-ChildItem -LiteralPath $run -Filter 'backup-manifest.json' -Recurse)
Check ($backup.Count -eq 1) 'One new verified backup receipt'
$receipt=Get-Content -LiteralPath $backup[0].FullName -Raw -Encoding UTF8 | ConvertFrom-Json
Check ($receipt.Verified -and $receipt.Snapshot.Count -eq 30) 'Receipt covers all 30 legacy tables'
& $launcher -Mode Rehearse -Database $database -AllowRehearsal -Confirmation ('REHEARSE|'+$server+'|'+$database+'|'+$restore) -BackupManifest $backup[0].FullName -RehearsalDatabase $restore
$rehearsal=@(Get-ChildItem -LiteralPath $run -Filter 'rehearsal-manifest.json' -Recurse)
$rehearsed=Get-Content -LiteralPath $rehearsal[0].FullName -Raw -Encoding UTF8 | ConvertFrom-Json
Check ($rehearsed.Restored -and $rehearsed.Applied -and $rehearsed.Preserved) 'Restore, approved SQL and nonempty legacy-data preservation'
Check ($rehearsed.Before -ceq $script:BaselineFingerprint -and $rehearsed.After -ceq $script:DeployedFingerprint) 'Expected before/after schema fingerprints'
Reject { & $launcher -Mode Rehearse -Database $database -AllowRehearsal -Confirmation ('REHEARSE|'+$server+'|'+$database+'|'+$restore) -BackupManifest $backup[0].FullName -RehearsalDatabase $restore } 'already exists' 'Existing restore database refused'
Reject { & $launcher -Mode Apply -Database $database -AllowTestDatabaseWrites -MaintenanceConfirmed -Confirmation ('APPLY|'+$server+'|'+$database) -BackupManifest $backup[0].FullName } 'successful rehearsal receipt' 'Apply requires rehearsal evidence'
& $launcher -Mode Apply -Database $database -AllowTestDatabaseWrites -MaintenanceConfirmed -Confirmation ('APPLY|'+$server+'|'+$database) -BackupManifest $backup[0].FullName -RehearsalManifest $rehearsal[0].FullName
$connection=Open-DeploymentConnection $context $database
try {
    Assert-DeployedSchema $connection
    Assert-DataSnapshot $before (Get-DataSnapshot $connection) 'Synthetic Apply'
    Check $true 'Standalone Apply preserves all legacy data; no mapping or seed'
    Reject { Apply-ReviewedSql $connection $false } 'baseline metadata mismatch' 'Already deployed schema cannot be applied again'
} finally { $connection.Dispose() }
& $launcher -Mode Verify -Database $database | Out-Null
Check $true 'Read-only Verify accepts newly deployed schema'
Write-Output ('Passed: '+$passed+', Failed: 0. Synthetic databases retained: '+$database+'; '+$restore)
