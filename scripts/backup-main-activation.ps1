param([switch]$MaintenanceConfirmed,[switch]$NewCheckpoint)
$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM.'}
foreach($driveName in @('C','F')){Assert-FreeSpace "${driveName}:\" 1GB}
$private=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../.qa'))
$prepared=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../RuntimeMain'))
$candidate=Join-Path $prepared 'production.candidate.json'
$activated=Test-Path -LiteralPath (Join-Path $prepared 'activation-completed.json')
if($activated){$candidate=Join-Path $prepared 'production.active.json'}
$config=Get-Content -LiteralPath $candidate -Raw -Encoding UTF8|ConvertFrom-Json
if(-not $activated -and ($config.Supervision.Workflow.Enabled -or $config.Supervision.Workflow.ProductionActivation.Approved -or $config.Internship.Preferences.Enabled -or $config.Internship.Preferences.ProductionActivation.Approved -or $config.Internship.PreferenceAllocation.Enabled)){throw 'Candidate must remain OFF and unapproved.'}
$context=New-DeploymentContext $repoRoot 'DO_AN_TOT_NGHIEP'
$sql=Open-DeploymentConnection $context 'DO_AN_TOT_NGHIEP';$master=Open-DeploymentConnection $context 'master'
try{
 Assert-LocalDeploymentServer $master
 if(-not $MaintenanceConfirmed){
  $hosts=@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object LocalPort -in 5107,5127|Select-Object LocalPort,OwningProcess)
  [pscustomobject]@{Mode='InspectOnly';Listeners=$hosts;OtherMainSessions=(Get-OtherSessionCount $sql);BackupCreated=$false;MainWritten=$false;RequiredAction='Owner stops their writer in an agreed window; then rerun with MaintenanceConfirmed.'}|ConvertTo-Json -Depth 4
  return
 }
 Assert-Quiescent $sql
 if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object LocalPort -in 5107,5127).Count){throw 'A main/trial listener is still present; no backup created.'}
 if((Test-Path -LiteralPath (Join-Path $prepared 'latest-backup.json')) -and -not $NewCheckpoint){throw 'A synchronized checkpoint already exists. Verify it; use NewCheckpoint explicitly only after source data changed.'}
 if(-not $activated){Assert-StorageSnapshot (Get-Content -LiteralPath (Join-Path $prepared 'main-storage-sources.json') -Raw -Encoding UTF8|ConvertFrom-Json)}
 $before=Get-ReleaseDataSnapshot $sql
 $service=Get-DeploymentServiceAccount $master
 $name='main-activation-backup-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')
 $destination=New-ProtectedDirectory $private $name $service
 $storage=@(
  @{Label='AppData';Path=(Join-Path $repoRoot 'App_Data');Exists=$true},
  @{Label='ApplicationKeys';Path=$config.Account.DataProtectionKeyDirectory;Exists=$true},
  @{Label='PreferenceKeys';Path=$config.Internship.Preferences.KeyDirectory;Exists=$true},
  @{Label='Tls';Path=(Join-Path $prepared 'tls');Exists=$true}
 )
 $appData=[IO.Path]::GetFullPath((Join-Path $repoRoot 'App_Data'))
 foreach($entry in @(@{Label='Avatars';Path=$config.Account.AvatarDirectory},@{Label='Supervision';Path=$config.Supervision.DraftDirectory},@{Label='InternshipFiles';Path=$config.Internship.FileDirectory},@{Label='ThesisFiles';Path=$config.Thesis.FileDirectory})){
  $path=[IO.Path]::GetFullPath($entry.Path)
  if(-not $path.Equals($appData,[StringComparison]::OrdinalIgnoreCase) -and -not $path.StartsWith($appData+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){$entry.Exists=Test-Path -LiteralPath $path -PathType Container;$storage+=,$entry}
 }
 foreach($entry in $storage){if($entry.Exists){[void](Get-SafeStorageFiles $entry.Path)}}
 $started=[DateTime]::UtcNow.ToString('o');$backup=Join-Path $destination 'database.bak'
 Invoke-DeploymentScalar $sql 'BACKUP DATABASE [DO_AN_TOT_NGHIEP] TO DISK=@file WITH COPY_ONLY,CHECKSUM,STOP_ON_ERROR' @{file=$backup} 180|Out-Null
 Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$backup} 120|Out-Null
 $copy=Copy-DeploymentStorage $storage (Join-Path $destination 'private-storage');Assert-StorageSnapshot $copy
 $configuration=Join-Path $destination 'private-configuration';[IO.Directory]::CreateDirectory($configuration)|Out-Null
 foreach($file in @((Join-Path $repoRoot 'appsettings.json'),(Join-Path $repoRoot 'appsettings.Development.json'),$candidate,(Join-Path $prepared 'preference-key-probe.dat'))){[IO.File]::Copy($file,(Join-Path $configuration ([IO.Path]::GetFileName($file))),$false)}
 Assert-Quiescent $sql
 Assert-DataSnapshot $before (Get-ReleaseDataSnapshot $sql) 'Main SQL changed during synchronized backup'
 $manifest=Join-Path $destination 'checkpoint.json'
 Write-NewJson $manifest @{Version=1;Purpose='Inactive main activation preparation';Database='DO_AN_TOT_NGHIEP';Server=$context.DataSource;Identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name;StartedUtc=$started;FinishedUtc=[DateTime]::UtcNow.ToString('o');BackupFile=$backup;BackupHash=(Get-FileHash $backup).Hash;ChecksumVerified=$true;Tables=$before;Storage=$copy;RestoreDatabasePerformed=$false;Activated=$false;PublishedAppHash=(Get-FileHash (Join-Path $repoRoot 'artifacts/publish/fixlab10/DoAnTotNghiep.dll')).Hash;CandidateHash=(Get-FileHash $candidate).Hash;ConfigurationHashes=@(Get-ChildItem -LiteralPath $configuration -File|ForEach-Object{@{File=$_.Name;SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash}})}
 & dotnet (Join-Path $repoRoot 'artifacts/bin/MainPreparation/release/MainPreparation.dll') --verify-backup $candidate $manifest (Join-Path $destination 'copied-key-recovery.json')
 if($LASTEXITCODE -ne 0){throw 'Backup copy key recovery failed; checkpoint retained, activation blocked.'}
 $pointer=Join-Path $prepared 'latest-backup.json';$value=@{Checkpoint=$manifest;VerifiedUtc=[DateTime]::UtcNow.ToString('o');RestoreDatabasePerformed=$false;Activated=$false}
 if(Test-Path -LiteralPath $pointer){
  [IO.File]::Copy($pointer,(Join-Path $prepared ('previous-backup-'+[DateTime]::UtcNow.Ticks+'.json')),$false)
  $temp=Join-Path $prepared ('.latest-'+[guid]::NewGuid().ToString('N')+'.tmp');Write-NewJson $temp $value;[IO.File]::Replace($temp,$pointer,$null)
 }else{Write-NewJson $pointer $value}
 'Synchronized main COPY_ONLY/CHECKSUM checkpoint verified;41 tables and private files unchanged, copied keys recover. No RESTORE DATABASE, activation or host restart.'
}finally{$sql.Dispose();$master.Dispose()}
