param([string]$ApprovalReference='',[switch]$DisableSelfFound)
$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.8){throw 'Requires1.8 GiB free RAM before opening the website.'}
foreach($driveName in @('C','F')){if((Get-PSDrive $driveName).Free -lt 21GB){throw 'Requires21 GiB free disk space.'}}
if(@(Get-NetTCPConnection -State Listen -LocalPort 5107 -ErrorAction SilentlyContinue).Count){throw '5107 occupied; the owner must stop their host. No process was replaced.'}
$folder=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../RuntimeMain'))
$active=Join-Path $folder 'production.active.json';$approvalFile=Join-Path $folder 'owner-activation-approval.json'
if(-not(Test-Path -LiteralPath $active) -or -not(Test-Path -LiteralPath $approvalFile)){
 if(-not(Test-Path -LiteralPath (Join-Path $folder 'owner-authorization-received.json'))){throw 'No owner authorization exists. The launcher cannot approve activation.'}
 & (Join-Path $PSScriptRoot 'activate-main-production.ps1')
}
$approval=Get-Content -LiteralPath $approvalFile -Raw -Encoding UTF8|ConvertFrom-Json
if([string]::IsNullOrWhiteSpace($ApprovalReference)){$ApprovalReference=[string]$approval.Reference}
if(-not $approval.Approved -or $ApprovalReference.Length -lt 10 -or $approval.Reference -cne $ApprovalReference -or $approval.ConfigurationSha256 -cne (Get-FileHash $active).Hash -or $approval.WindowsIdentity -cne [Security.Principal.WindowsIdentity]::GetCurrent().Name){throw 'Exact owner/config/identity activation approval required.'}
$prepared=Get-Content -LiteralPath (Join-Path $folder 'prepared.json') -Raw -Encoding UTF8|ConvertFrom-Json
if(-not(Test-Path -LiteralPath ('Cert:\CurrentUser\Root\'+$prepared.CertificateThumbprint))){throw 'The exact prepared localhost certificate has not been trusted by its owner.'}
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
$candidatePath=Join-Path $folder 'self-found-release.json'
$candidate=if(Test-Path -LiteralPath $candidatePath){Get-Content -LiteralPath $candidatePath -Raw -Encoding UTF8|ConvertFrom-Json}else{$null}
$enableSelfFound=$false
$publish=Join-Path $repoRoot 'artifacts/publish/fixlab10'
if($candidate){
 if($candidate.Database -cne 'DO_AN_TOT_NGHIEP' -or $candidate.WindowsIdentity -cne $approval.WindowsIdentity -or
    $candidate.ConfigurationSha256 -cne $approval.ConfigurationSha256 -or $candidate.ApprovalReference -cne $ApprovalReference -or
    $candidate.OwnerApproval.Length -lt 10 -or $candidate.Commit -cnotmatch '^[0-9a-f]{40}$'){throw 'Invalid self-found release approval.'}
 if((Get-FileHash -LiteralPath $candidate.PublishReceipt).Hash -cne $candidate.PublishReceiptHash -or
    (Get-FileHash -LiteralPath $candidate.DeploymentReceipt).Hash -cne $candidate.DeploymentReceiptHash){throw 'Self-found release evidence changed.'}
 $publishReceipt=Get-Content -LiteralPath $candidate.PublishReceipt -Raw -Encoding UTF8|ConvertFrom-Json
 $deploymentReceipt=Get-Content -LiteralPath $candidate.DeploymentReceipt -Raw -Encoding UTF8|ConvertFrom-Json
 $checkpoint=Get-Content -LiteralPath $candidate.Checkpoint -Raw -Encoding UTF8|ConvertFrom-Json
 $publish=Join-Path $repoRoot ('artifacts/publish/self-found-'+$candidate.Commit)
 if($publishReceipt.Directory -cne $publish -or $publishReceipt.Commit -cne $candidate.Commit -or
    $publishReceipt.Configuration -cne 'Release' -or -not $publishReceipt.PrivateInventoryPassed -or
    $deploymentReceipt.Mode -cne 'Apply' -or $deploymentReceipt.Target -cne 'DO_AN_TOT_NGHIEP' -or -not $deploymentReceipt.Preserved -or
    $deploymentReceipt.After -cne '2FE157357AD7B8CF5B82EADA85BEB85B0D9C1D23174B71D62374E8845DFB2F3B' -or
    $deploymentReceipt.BackupHash -cne $checkpoint.BackupHash -or
    (Get-FileHash -LiteralPath (Join-Path $publish 'DoAnTotNghiep.dll')).Hash -cne $publishReceipt.BinaryHash){throw 'Self-found release, schema or backup evidence does not match.'}
 $enableSelfFound=-not $DisableSelfFound
}else{
 $latest=Get-Content -LiteralPath (Join-Path $folder 'latest-backup.json') -Raw -Encoding UTF8|ConvertFrom-Json
 $checkpoint=Get-Content -LiteralPath $latest.Checkpoint -Raw -Encoding UTF8|ConvertFrom-Json
 if((Get-FileHash (Join-Path $publish 'DoAnTotNghiep.dll')).Hash -cne $checkpoint.PublishedAppHash){throw 'Published binary changed since the synchronized checkpoint.'}
 $publishReceipt=Get-Content -LiteralPath (Join-Path $repoRoot '.qa/test-results/fixlab10/publish-receipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
}
if((Get-FileHash $checkpoint.BackupFile).Hash -cne $checkpoint.BackupHash -or -not $checkpoint.ChecksumVerified){throw 'Reviewed synchronized backup required.'}
if(@(Get-SafeStorageFiles $publish).Count -ne @($publishReceipt.Files).Count){throw 'Unexpected number of published files.'}
foreach($entry in $publishReceipt.Files){
 $resolved=[IO.Path]::GetFullPath((Join-Path $publish $entry.File))
 if(-not $resolved.StartsWith($publish+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $resolved).Hash -cne $entry.SHA256){throw 'Published files differ from the reviewed release.'}
}
$completed=Join-Path $folder 'activation-completed.json'
if(Test-Path -LiteralPath $completed){
 $receipt=Get-Content -LiteralPath $completed -Raw -Encoding UTF8|ConvertFrom-Json
 if($receipt.Reference -cne $ApprovalReference -or $receipt.ConfigurationSha256 -cne $approval.ConfigurationSha256 -or $receipt.WindowsIdentity -cne $approval.WindowsIdentity){throw 'Existing activation receipt differs; owner must review configuration changes.'}
}else{Assert-StorageSnapshot $checkpoint.Storage}
$context=New-DeploymentContext $repoRoot 'DO_AN_TOT_NGHIEP';$sql=Open-DeploymentConnection $context 'DO_AN_TOT_NGHIEP'
try{
 Assert-Quiescent $sql
 if($candidate -and (Get-SchemaFingerprint $sql) -cne $deploymentReceipt.After){throw 'Production does not have the reviewed self-found schema.'}
 if(-not(Test-Path -LiteralPath $completed)){Assert-DataSnapshot $checkpoint.Tables (Get-ReleaseDataSnapshot $sql) 'SQL changed since the synchronized checkpoint; take a fresh backup first'}
}finally{$sql.Dispose()}
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
$previousSelfFound=[Environment]::GetEnvironmentVariable('Internship__SelfFound__Enabled','Process')
$previousMail=[Environment]::GetEnvironmentVariable('StudentAccountEmail__Enabled','Process')
try{
 $env:Internship__SelfFound__Enabled=$enableSelfFound.ToString().ToLowerInvariant()
 $env:StudentAccountEmail__Enabled='false'
 & dotnet (Join-Path $repoRoot 'artifacts/bin/MainPreparation/release/MainPreparation.dll') --run-approved $active $publish $ApprovalReference
 if($LASTEXITCODE -ne 0){throw 'Approved Production host exited with an error.'}
}finally{
 [Environment]::SetEnvironmentVariable('Internship__SelfFound__Enabled',$previousSelfFound,'Process')
 [Environment]::SetEnvironmentVariable('StudentAccountEmail__Enabled',$previousMail,'Process')
}
