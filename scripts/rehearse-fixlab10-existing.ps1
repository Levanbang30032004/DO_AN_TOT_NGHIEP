param([switch]$MaintenanceConfirmed,[switch]$RehearseExistingMainRestore)
$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if(-not $MaintenanceConfirmed -or -not $RehearseExistingMainRestore){throw 'Explicit rehearsal and maintenance flags required. No database is created.'}
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM.'}
foreach($name in @('C','F')){Assert-FreeSpace "${name}:\" 1GB}
$target='DO_AN_STAGE1_TEST_RESTORE_STAGE3_20261129'
$context=New-DeploymentContext $repoRoot 'DO_AN_TOT_NGHIEP'
$main=Open-DeploymentConnection $context 'DO_AN_TOT_NGHIEP';$master=Open-DeploymentConnection $context 'master';$restore=$null
try{
 Assert-LocalDeploymentServer $master;Assert-Quiescent $main
 $folder=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../.qa/fixlab10-backup-main'))
 $manifest=Get-Content -LiteralPath (Join-Path $folder 'checkpoint.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($manifest.Database -cne 'DO_AN_TOT_NGHIEP' -or $manifest.Server -cne $context.DataSource -or -not $manifest.ChecksumVerified -or (Get-FileHash -LiteralPath $manifest.BackupFile -Algorithm SHA256).Hash -cne $manifest.BackupHash){throw 'Reviewed synchronized main backup required.'}
 Assert-StorageSnapshot $manifest.Storage
 Assert-DataSnapshot $manifest.Tables (Get-ReleaseDataSnapshot $main) 'Main has changed since checkpoint; no restore rehearsal'
 $state=Invoke-DeploymentScalar $master 'SELECT user_access_desc FROM sys.databases WHERE name=@name' @{name=$target}
 if($state -cne 'RESTRICTED_USER'){throw 'Existing approved restore must remain RESTRICTED_USER; no access mode is changed.'}
 $sessions=Invoke-DeploymentScalar $master 'SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id=DB_ID(@name)' @{name=$target}
 if($sessions -ne 0){throw 'Existing restore is in use; no sessions killed.'}
 $files=Invoke-DeploymentTable $master 'SELECT name,physical_name,type FROM sys.master_files WHERE database_id=DB_ID(@name) ORDER BY file_id' @{name=$target}
 if($files.Rows.Count -ne 2){throw 'Expected exactly the previously reviewed existing data/log files.'}
 $parent=[IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'DoAnStage3Protected-20261129')).TrimEnd('\')+'\'
 foreach($file in $files.Rows){$absolute=[IO.Path]::GetFullPath([string]$file.physical_name);if(-not $absolute.StartsWith($parent,[StringComparison]::OrdinalIgnoreCase) -or -not(Test-Path -LiteralPath $absolute -PathType Leaf)){throw 'Existing restore path escaped reviewed protected restore directory.'}}
 $restore=Open-DeploymentConnection $context $target
 $oldSchema=Get-SchemaFingerprint $restore;$oldTables=Get-ReleaseDataSnapshot $restore
 $restore.Dispose();$restore=$null
 $history=Join-Path $folder 'previous-restore-copy.bak'
 if(Test-Path -LiteralPath $history){throw 'Rehearsal evidence already exists; never repeat/overwrite it blindly.'}
 Invoke-DeploymentScalar $master ('BACKUP DATABASE '+(Quote-SqlIdentifier $target)+' TO DISK=@file WITH COPY_ONLY,CHECKSUM,STOP_ON_ERROR') @{file=$history} 180|Out-Null
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$history} 120|Out-Null
 $params=@{backup=$manifest.BackupFile;data=[string]$files.Rows[0].physical_name;log=[string]$files.Rows[1].physical_name}
 # Restore into the named existing, quiescent rehearsal only; never main/shared.
 # Preserve its previous contents as a separately checked COPY_ONLY backup first.
 $statement='RESTORE DATABASE '+(Quote-SqlIdentifier $target)+" FROM DISK=@backup WITH REPLACE,RESTRICTED_USER,MOVE N'DO_AN_TOT_NGHIEP' TO @data,MOVE N'DO_AN_TOT_NGHIEP_log' TO @log,CHECKSUM,STOP_ON_ERROR"
 Invoke-DeploymentScalar $master $statement $params 180|Out-Null
 $restore=Open-DeploymentConnection $context $target
 Invoke-DeploymentScalar $restore ('DBCC CHECKDB ('+(Quote-SqlIdentifier $target)+') WITH NO_INFOMSGS,ALL_ERRORMSGS') @{} 180|Out-Null
 $schema=Get-SchemaFingerprint $restore
 if($schema -cne (Get-SchemaFingerprint $main)){throw 'Restored full metadata differs from main.'}
 Assert-DataSnapshot $manifest.Tables (Get-ReleaseDataSnapshot $restore) 'Restored SQL differs from synchronized checkpoint'
 Assert-DataSnapshot $manifest.Tables (Get-ReleaseDataSnapshot $main) 'Main changed during rehearsal'
 Assert-StorageSnapshot $manifest.Storage
 $receipt=[ordered]@{Source='DO_AN_TOT_NGHIEP';ExistingTarget=$target;CreatedDatabase=$false;SourceBackupHash=$manifest.BackupHash;PreviousRestoreBackupHash=(Get-FileHash -LiteralPath $history -Algorithm SHA256).Hash;PreviousRestoreSchema=$oldSchema;PreviousRestoreTables=$oldTables;RestoredSchema=$schema;RestoredExactTables=@($manifest.Tables).Count;CheckDbPassed=$true;RestrictedUser=$true;NoHostOnRestoredData=$true;MainOrSharedRestored=$false;FilesUnchanged=$true;CheckedUtc=[DateTime]::UtcNow.ToString('o')}
 Write-NewJson (Join-Path $folder 'restore-rehearsal.json') $receipt
 [pscustomobject]@{RestoredExactTables=$receipt.RestoredExactTables;CheckDbPassed=$true;ExistingTarget=$target;MainOrSharedRestored=$false}|ConvertTo-Json
}finally{if($restore){$restore.Dispose()};$main.Dispose();$master.Dispose()}
