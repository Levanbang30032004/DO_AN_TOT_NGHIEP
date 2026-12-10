param(
 [ValidateSet('DO_AN_STAGE1_TEST_STAGE3_20261128','DO_AN_TOT_NGHIEP')][string]$Database='DO_AN_STAGE1_TEST_STAGE3_20261128',
 [switch]$MaintenanceConfirmed,
 [switch]$Verify
)
$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
$context=New-DeploymentContext $repoRoot $Database
$sql=Open-DeploymentConnection $context $Database;$master=Open-DeploymentConnection $context 'master'
try{
 Assert-LocalDeploymentServer $master
 if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM.'}
 foreach($name in @('C','F')){Assert-FreeSpace "${name}:\" 1GB}
 $private=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../.qa'))
 $label=if($Database -eq 'DO_AN_TOT_NGHIEP'){'main'}else{'shared'}
 $destination=Join-Path $private ('fixlab10-backup-'+$label)
 $manifestPath=Join-Path $destination 'checkpoint.json'
 if($Verify){
  $manifest=Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8|ConvertFrom-Json
  if($manifest.Database -cne $Database -or $manifest.Server -cne $context.DataSource -or (Get-FileHash -LiteralPath $manifest.BackupFile -Algorithm SHA256).Hash -cne $manifest.BackupHash){throw 'Backup target/hash differs.'}
  Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$manifest.BackupFile} 120|Out-Null
  Assert-StorageSnapshot $manifest.Storage
  'Existing SQL checksum and original/copied private storage hashes verified. No RESTORE DATABASE executed.'
  return
 }
 if(-not $MaintenanceConfirmed){throw 'Explicit MaintenanceConfirmed is required after writer/host ownership has been checked.'}
 Assert-Quiescent $sql
 if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object{$_.LocalPort -in @(5107,5127)}).Count){throw 'Acceptance/main listener still present; no backup while writers may run.'}
 if(Test-Path -LiteralPath $destination){throw 'Checkpoint already exists; verify it rather than overwrite or duplicate.'}
 $storage=if($Database -eq 'DO_AN_TOT_NGHIEP'){
  $mainConfig=Get-Content -LiteralPath (Join-Path $repoRoot '.qa/test-results/fixlab10/main-readiness.json') -Raw -Encoding UTF8|ConvertFrom-Json
  if(-not $mainConfig.SqlConnected -or -not $mainConfig.SchemaVerified -or $mainConfig.Database -cne $Database){throw 'Reviewed main readiness required.'}
  $all=@($mainConfig.Storage|ForEach-Object{@{Label=$_.Name;Path=$_.Path;Exists=$_.Exists}})
  $all+=@{Label='ApplicationKeys';Path=$mainConfig.KeyDirectory;Exists=(Test-Path -LiteralPath $mainConfig.KeyDirectory -PathType Container)}
  # Preferences are inside InternshipFiles; an explicitly configured independent
  # key ring must also be captured even before that workflow is enabled.
  $cfg=Get-Content -LiteralPath (Join-Path $repoRoot 'appsettings.Development.json') -Raw -Encoding UTF8|ConvertFrom-Json
  $prefKey=[Environment]::GetEnvironmentVariable('Internship__Preferences__KeyDirectory')
  if(-not $prefKey -and $cfg.Internship.Preferences){$prefKey=$cfg.Internship.Preferences.KeyDirectory}
  if($prefKey){$all+=@{Label='PreferenceKeys';Path=[IO.Path]::GetFullPath($prefKey);Exists=(Test-Path -LiteralPath $prefKey -PathType Container)}}
  $all
 }else{
  @(
   @{Label='Supervision';Path=(Join-Path $repoRoot '.qa/test-results/fixlab03-workflow-20261208/private-supervision');Exists=$true},
   @{Label='ApplicationKeys';Path=(Join-Path $repoRoot '.qa/test-results/fixlab03-workflow-20261208/private-keys');Exists=$true},
   @{Label='InternshipFiles';Path=(Join-Path $repoRoot '.qa/test-results/fixlab05/private-files');Exists=$true},
   @{Label='PreferenceKeys';Path=(Join-Path $repoRoot '.qa/test-results/fixlab05/private-keys');Exists=$true},
   @{Label='ThesisFiles';Path=(Join-Path $repoRoot '.qa/test-results/fixlab04/thesis-files');Exists=$true}
  )
 }
 foreach($entry in $storage){if($entry.Exists){[void](Get-SafeStorageFiles $entry.Path)}}
 $before=Get-ReleaseDataSnapshot $sql
 $service=Get-DeploymentServiceAccount $master
 [void](New-ProtectedDirectory $private ('fixlab10-backup-'+$label) $service)
 $started=[DateTime]::UtcNow.ToString('o')
 $backup=Join-Path $destination 'database.bak'
 # Exact allowlisted identifier; no INIT, REPLACE, DDL or database creation.
 $command='BACKUP DATABASE '+(Quote-SqlIdentifier $Database)+' TO DISK=@file WITH COPY_ONLY,CHECKSUM,STOP_ON_ERROR'
 Invoke-DeploymentScalar $sql $command @{file=$backup} 180|Out-Null
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$backup} 120|Out-Null
 $copy=Copy-DeploymentStorage $storage (Join-Path $destination 'private-storage')
 Assert-StorageSnapshot $copy
 Assert-Quiescent $sql
 Assert-DataSnapshot $before (Get-ReleaseDataSnapshot $sql) 'SQL changed while taking checkpoint'
 $config=@('appsettings.json','appsettings.Development.json')|ForEach-Object{[pscustomobject]@{File=$_;SHA256=(Get-FileHash -LiteralPath (Join-Path $repoRoot $_) -Algorithm SHA256).Hash}}
 $configTarget=Join-Path $destination 'private-configuration'
 [IO.Directory]::CreateDirectory($configTarget)|Out-Null
 foreach($item in $config){[IO.File]::Copy((Join-Path $repoRoot $item.File),(Join-Path $configTarget $item.File),$false);if((Get-FileHash -LiteralPath (Join-Path $configTarget $item.File) -Algorithm SHA256).Hash -cne $item.SHA256){throw 'Private configuration copy mismatch.'}}
 Write-NewJson $manifestPath ([ordered]@{Version=1;Database=$Database;Server=$context.DataSource;StartedUtc=$started;FinishedUtc=[DateTime]::UtcNow.ToString('o');BackupFile=$backup;BackupHash=(Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash;ChecksumVerified=$true;RestoreDatabasePerformed=$false;Identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name;Storage=$copy;Tables=$before;ConfigurationHashes=@($config)})
 "FIXLAB10 synchronized checkpoint ${label}: SQL COPY_ONLY/CHECKSUM verified; private file/key/binding hashes verified. Restore rehearsal remains a separate authorized action."
}finally{$sql.Dispose();$master.Dispose()}
