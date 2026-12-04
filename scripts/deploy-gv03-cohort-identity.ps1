[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Preflight','Backup','Rehearse','ApplyShared','Apply','Verify')][string]$Mode,[switch]$Authorized)
$ErrorActionPreference='Stop'
if(!$Authorized){throw 'Separate owner approval is required.'}
. (Join-Path $PSScriptRoot 'gv03-cohort-fix-common.ps1')
$root=Split-Path $PSScriptRoot -Parent
$workspace=Split-Path (Split-Path $root -Parent) -Parent
$private=Join-Path $workspace '.qa/gv03-cohort-fix-20261203'
$path=Join-Path $root 'database/deployment/20261203_GV03_CohortIdentity.sql'
$sql=[IO.File]::ReadAllText($path);$sqlHash=(Get-FileHash -LiteralPath $path).Hash
$oldMain='C99C1C31328874D9A16DA0AC46C4881DB8A0BF4EA45695FEFCBD10634B4927F6'
$oldShared='487961B99085EC9915C8C5B547D91B3E5832C4903338C4E81EA034B7941CB3CE'
$ram=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
if($ram -lt 1.2){throw ('RAM guard: '+[math]::Round($ram,2)+' GiB')}
Assert-FreeSpace $root 2GB;Assert-FreeSpace $env:SystemDrive 1GB
$ctx=New-DeploymentContext $root 'DO_AN_TOT_NGHIEP'
$c=$null;$master=$null
function Assert-CohortIdle($Connection,[switch]$Shared){
 $sessions=Invoke-DeploymentTable $Connection 'SELECT s.program_name,s.status,s.open_transaction_count,r.session_id AS request_id FROM sys.dm_exec_sessions s LEFT JOIN sys.dm_exec_requests r ON r.session_id=s.session_id WHERE s.is_user_process=1 AND s.session_id<>@@SPID AND (s.database_id=DB_ID() OR r.database_id=DB_ID())'
 foreach($s in $sessions.Rows){if($s.program_name -cne 'Microsoft SQL Server Management Studio' -or $s.status -cne 'sleeping' -or $s.open_transaction_count -ne 0 -or $s.request_id -isnot [DBNull]){throw 'Other active/unidentified SQL session; stop before DDL/backup.'}}
 if(!$Shared -and @(Get-CimInstance Win32_Process|Where-Object {$_.Name -in @('w3wp.exe','iisexpress.exe','DoAnTotNghiep.exe') -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'DoAnTotNghiep')}).Count){throw 'Application writer is running; no process is stopped automatically.'}
}
function Assert-CohortCheckDb($Connection,[string]$Name){
 $rows=Invoke-DeploymentTable $Connection ('DBCC CHECKDB ('+(Quote-SqlIdentifier $Name)+') WITH NO_INFOMSGS, ALL_ERRORMSGS, MAXDOP=1')
 if($rows.Rows.Count){throw 'CHECKDB reported errors; no further writes.'}
}
function Apply-CohortFix($Connection,$Snapshot,[string]$Expected=''){
 Assert-CohortFixSql $Connection $sql
 $tx=$Connection.BeginTransaction([Data.IsolationLevel]::Serializable)
 try{
  Invoke-CohortFixSql $Connection $tx $sql
  Assert-DataSnapshot $Snapshot (Get-CohortFixSnapshot $Connection $Snapshot $tx) 'Cohort correction changed business data'
  $fingerprint=Get-CohortFixFingerprint $Connection $tx
  if($Expected -and $fingerprint -cne $Expected){throw 'Exact rehearsed metadata mismatch; rollback.'}
  $tx.Commit();return $fingerprint
 }catch{$tx.Rollback();throw}finally{$tx.Dispose()}
}
try{
 $c=Open-DeploymentConnection $ctx $ctx.Database;$master=Open-DeploymentConnection $ctx 'master'
 Assert-LocalDeploymentServer $master
 $identity=Get-DeploymentIdentity $c
 $service=Get-DeploymentServiceAccount $master
 if(!(Test-Path -LiteralPath $private)){$private=New-ProtectedDirectory (Split-Path $private -Parent) (Split-Path $private -Leaf) $service}
 if(!(Get-Acl -LiteralPath $private).AreAccessRulesProtected -or (Get-Item -LiteralPath $private).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Expected protected private directory.'}
 $check=Get-Content -LiteralPath (Join-Path $root '.qa/test-results/cohort-fix-20261203/shared-checks.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($check.Kind -cne 'GV03CohortIdentityChecks' -or $check.SqlHash -cne $sqlHash -or $check.Failed -ne 0 -or $check.Passed -ne 11 -or !$check.SharedDdlRolledBack -or !$check.AllExistingTablesPreserved -or $check.PreservedTables -lt 40){throw 'All scoped native checks and full preservation must pass for this SQL hash.'}
 $manifest=Join-Path $private 'backup-manifest.json';$rehearsal=Join-Path $private ('rehearsal-'+$sqlHash+'.json');$receipt=Join-Path $private 'main-ddl-receipt.json'
 if($Mode -eq 'Preflight'){
  $schema=Get-SchemaFingerprint $c
  if($schema -cne $oldMain -and !(Test-Path -LiteralPath $receipt)){throw 'Unrecognized main baseline.'}
  $size=[long](Invoke-DeploymentScalar $c 'SELECT SUM(CONVERT(bigint,size))*8192 FROM sys.database_files')
  Write-Output ('Main schema='+$schema+'; allocated MiB='+[math]::Round($size/1MB,2)+'; native checks='+$check.Passed)
  return
 }
 if($Mode -eq 'ApplyShared'){
  $sharedCtx=New-DeploymentContext $root 'DO_AN_STAGE1_TEST_STAGE3_20261128';$sc=Open-DeploymentConnection $sharedCtx $sharedCtx.Database
  try{
   $fp=Get-SchemaFingerprint $sc
   if($fp -ceq $check.After){Write-Output 'PASS shared correction already applied; no repeat DDL.';return}
   if($fp -cne $oldShared){throw 'Unexpected shared schema; no reset.'}
   Assert-CohortIdle $sc -Shared
   $before=Get-CohortFixSnapshot $sc;$after=Apply-CohortFix $sc $before $check.After
   Write-NewJson (Join-Path $private 'shared-ddl-receipt.json') @{Kind='CohortFixShared';SqlHash=$sqlHash;Before=$fp;After=$after;Preserved=$true;Tables=$before.Count;At=[DateTimeOffset]::UtcNow.ToString('o')}
   Write-Output ('PASS shared exact metadata and preservation: '+$after)
  }finally{$sc.Dispose()};return
 }
 if($Mode -eq 'Backup'){
  Assert-CohortIdle $c
  if((Get-SchemaFingerprint $c) -cne $oldMain){throw 'Unexpected pre-backup main schema.'}
  if(Test-Path -LiteralPath $manifest){
   $existing=Get-Content -LiteralPath $manifest -Raw -Encoding UTF8|ConvertFrom-Json
   if($existing.SqlHash -cne $sqlHash -or (Get-FileHash -LiteralPath $existing.BackupFile).Hash -cne $existing.BackupHash){throw 'Existing backup identity mismatch.'}
   Assert-DataSnapshot $existing.Snapshot (Get-CohortFixSnapshot $c) 'Main changed since protected backup';Assert-StorageSnapshot $existing.Storage
   Write-Output 'PASS existing protected backup reused.';return
  }
  Assert-CohortCheckDb $c $ctx.Database
  $snapshot=Get-CohortFixSnapshot $c;$storage=Get-DeploymentStorage $root
  $size=[long](Invoke-DeploymentScalar $c 'SELECT SUM(CONVERT(bigint,size))*8192 FROM sys.database_files')
  Assert-FreeSpace $private ($size+(Get-StorageBytes $storage)+1GB)
  $dir=New-ProtectedDirectory $private 'backup' $service;$file=Join-Path $dir 'database.bak'
  Invoke-DeploymentScalar $master 'BACKUP DATABASE [DO_AN_TOT_NGHIEP] TO DISK=@file WITH COPY_ONLY,CHECKSUM,NOINIT,NOFORMAT,STOP_ON_ERROR' @{file=$file} 600|Out-Null
  Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$file} 600|Out-Null
  $copied=Copy-DeploymentStorage $storage (Join-Path $dir 'storage')
  Assert-DataSnapshot $snapshot (Get-CohortFixSnapshot $c) 'Main changed during backup';Assert-StorageSnapshot $copied;Assert-CohortIdle $c
  Write-NewJson $manifest @{Kind='CohortFixBackup';Database=$ctx.Database;Server=$identity.Server;Before=$oldMain;SqlHash=$sqlHash;BackupFile=$file;BackupHash=(Get-FileHash -LiteralPath $file).Hash;Snapshot=$snapshot;Storage=$copied;At=[DateTimeOffset]::UtcNow.ToString('o')}
  Write-Output ('PASS current main COPY_ONLY/CHECKSUM/VERIFYONLY, '+$snapshot.Count+' complete tables and private files/keys.');return
 }
 $b=Get-Content -LiteralPath $manifest -Raw -Encoding UTF8|ConvertFrom-Json
 if($b.Kind -cne 'CohortFixBackup' -or $b.Database -cne $ctx.Database -or $b.Server -cne $identity.Server -or $b.SqlHash -cne $sqlHash -or (Get-FileHash -LiteralPath $b.BackupFile).Hash -cne $b.BackupHash){throw 'Protected backup proof mismatch.'}
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$b.BackupFile} 600|Out-Null
 Assert-StorageSnapshot $b.Storage
 if($Mode -eq 'Rehearse'){
  Assert-CohortIdle $c
  Assert-DataSnapshot $b.Snapshot (Get-CohortFixSnapshot $c) 'Current main differs from backup'
  if(Test-Path -LiteralPath $rehearsal){$p=Get-Content -LiteralPath $rehearsal -Raw -Encoding UTF8|ConvertFrom-Json;if($p.SqlHash -cne $sqlHash -or $p.BackupHash -cne $b.BackupHash -or !$p.Preserved){throw 'Rehearsal proof mismatch.'};Write-Output ('PASS existing rehearsal reused: '+$p.After);return}
  $restore='DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129';$rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Invoke-DeploymentScalar $master 'SELECT user_access_desc FROM sys.databases WHERE name=@name' @{name=$restore}) -cne 'RESTRICTED_USER' -or (Get-OtherSessionCount $rc) -ne 0){throw 'Recovery database must be the existing restricted/idle copy.'}
   if((Get-SchemaFingerprint $rc) -cne $oldMain){throw 'Existing recovery copy has an unrecognized schema.'}
   # Verify the old copy against its historical protected backup before reusing it.
   $legacy=Get-Content -LiteralPath (Join-Path $workspace '.qa/gv07-private-20261130/backup-manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
   if($legacy.Kind -cne 'GV07Backup' -or (Get-FileHash -LiteralPath $legacy.BackupFile).Hash -cne $legacy.BackupHash){throw 'Historical recovery backup proof mismatch; preserve the existing copy.'}
   Assert-DataSnapshot $legacy.Snapshot (Get-CohortFixSnapshot $rc $legacy.Snapshot) 'Existing recovery history differs from its protected source'
   if((Invoke-DeploymentScalar $rc 'SELECT (SELECT COUNT(*) FROM dbo.DefenseCouncils)+(SELECT COUNT(*) FROM dbo.DefenseCouncilMembers)+(SELECT COUNT(*) FROM dbo.ThesisDefenseSchedules)+(SELECT COUNT(*) FROM dbo.ThesisEnterpriseAssignments)+(SELECT COUNT(*) FROM dbo.Evaluations WHERE DefenseScheduleId IS NOT NULL OR ThesisEnterpriseAssignmentId IS NOT NULL)') -ne 0){throw 'Unexpected newer business data in recovery copy; preserve it.'}
   Write-NewJson (Join-Path $private 'recovery-before-reuse.json') @{Kind='CohortFixRecoveryPrecheck';Schema=$oldMain;Snapshot=(Get-CohortFixSnapshot $rc);HistoricalBackupHash=$legacy.BackupHash;PreservedHistoricalSource=$true}
  }finally{$rc.Dispose()}
  $files=Invoke-DeploymentTable $master 'RESTORE FILELISTONLY FROM DISK=@file' @{file=$b.BackupFile}
  $current=Invoke-DeploymentTable $master 'SELECT type,physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$restore}
  $mainFiles=Invoke-DeploymentTable $master 'SELECT physical_name FROM sys.master_files WHERE database_id=DB_ID(@name)' @{name=$ctx.Database}
  if($files.Rows.Count -ne 2 -or $current.Rows.Count -ne 2){throw 'Expected existing two-file recovery copy.'}
  $data=[string]($current.Rows|Where-Object type -eq 0).physical_name;$log=[string]($current.Rows|Where-Object type -eq 1).physical_name
  if(!$data -or !$log -or $data -in @($mainFiles.Rows.physical_name) -or $log -in @($mainFiles.Rows.physical_name)){throw 'Recovery/main file path overlap.'}
  Invoke-DeploymentScalar $master ('RESTORE DATABASE '+(Quote-SqlIdentifier $restore)+' FROM DISK=@file WITH REPLACE,CHECKSUM,STOP_ON_ERROR,MOVE @dn TO @dp,MOVE @ln TO @lp') @{file=$b.BackupFile;dn=[string]($files.Rows|Where-Object Type -eq 'D').LogicalName;dp=$data;ln=[string]($files.Rows|Where-Object Type -eq 'L').LogicalName;lp=$log} 600|Out-Null
  Invoke-DeploymentScalar $master ('ALTER DATABASE '+(Quote-SqlIdentifier $restore)+' SET RESTRICTED_USER')|Out-Null
  $rc=Open-DeploymentConnection $ctx $restore
  try{
   if((Get-SchemaFingerprint $rc) -cne $oldMain){throw 'Restored metadata mismatch.'}
   Assert-DataSnapshot $b.Snapshot (Get-CohortFixSnapshot $rc) 'Actual restore differs from the complete main backup'
   Assert-CohortCheckDb $rc $restore;$after=Apply-CohortFix $rc $b.Snapshot;Assert-CohortCheckDb $rc $restore
   Write-NewJson $rehearsal @{Kind='CohortFixRehearsal';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Before=$oldMain;After=$after;Preserved=$true;Tables=$b.Snapshot.Count;Recovery=$restore;At=[DateTimeOffset]::UtcNow.ToString('o')}
   Write-Output ('PASS actual current-backup recovery and one-trigger rehearsal: '+$after)
  }finally{$rc.Dispose()};return
 }
 $proof=Get-Content -LiteralPath $rehearsal -Raw -Encoding UTF8|ConvertFrom-Json
 if($proof.Kind -cne 'CohortFixRehearsal' -or $proof.SqlHash -cne $sqlHash -or $proof.BackupHash -cne $b.BackupHash -or !$proof.Preserved){throw 'Rehearsal must bind current SQL and backup hashes.'}
 Assert-DataSnapshot $b.Snapshot (Get-CohortFixSnapshot $c) 'Main business data differs from protected backup'
 if($Mode -eq 'Apply'){
  Assert-CohortIdle $c
  if(Test-Path -LiteralPath $receipt){throw 'Main correction already recorded; use Verify, never repeat Apply.'}
  if((Get-SchemaFingerprint $c) -cne $oldMain){throw 'Unexpected main schema; no DDL.'}
  $after=Apply-CohortFix $c $b.Snapshot $proof.After
  Write-NewJson $receipt @{Kind='CohortFixMain';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Before=$oldMain;After=$after;Preserved=$true;Tables=$b.Snapshot.Count;At=[DateTimeOffset]::UtcNow.ToString('o')}
  Write-Output ('PASS main one-trigger correction and complete preservation: '+$after);return
 }
 if((Get-SchemaFingerprint $c) -cne $proof.After){throw 'Final exact metadata mismatch.'}
 Assert-CohortCheckDb $c $ctx.Database
 $verifyReceipt=Join-Path $private 'main-verify-receipt.json'
 if(!(Test-Path -LiteralPath $verifyReceipt)){Write-NewJson $verifyReceipt @{Kind='CohortFixMainVerified';SqlHash=$sqlHash;BackupHash=$b.BackupHash;Schema=$proof.After;Tables=$b.Snapshot.Count;AllRowsPreserved=$true;PrivateFilesAndKeysPreserved=$true;CheckDbPassed=$true;At=[DateTimeOffset]::UtcNow.ToString('o')}}
 Write-Output ('PASS main '+$b.Snapshot.Count+' complete tables, private files/keys, metadata and CHECKDB; no business assignment fabricated.')
}finally{if($c){$c.Dispose()};if($master){$master.Dispose()}}
