param([string]$ApprovalReference='')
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
$latest=Get-Content -LiteralPath (Join-Path $folder 'latest-backup.json') -Raw -Encoding UTF8|ConvertFrom-Json
$checkpoint=Get-Content -LiteralPath $latest.Checkpoint -Raw -Encoding UTF8|ConvertFrom-Json
if((Get-FileHash $checkpoint.BackupFile).Hash -cne $checkpoint.BackupHash -or -not $checkpoint.ChecksumVerified){throw 'Reviewed synchronized backup required.'}
if((Get-FileHash (Join-Path $repoRoot 'artifacts/publish/fixlab10/DoAnTotNghiep.dll')).Hash -cne $checkpoint.PublishedAppHash){throw 'Published binary changed since the synchronized checkpoint.'}
$publish=Join-Path $repoRoot 'artifacts/publish/fixlab10'
$publishReceipt=Get-Content -LiteralPath (Join-Path $repoRoot '.qa/test-results/fixlab10/publish-receipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
foreach($entry in $publishReceipt.Files){
 $resolved=[IO.Path]::GetFullPath((Join-Path $publish $entry.File))
 if(-not $resolved.StartsWith($publish+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $resolved).Hash -cne $entry.SHA256){throw 'Published files differ from the reviewed release.'}
}
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
$completed=Join-Path $folder 'activation-completed.json'
if(Test-Path -LiteralPath $completed){
 $receipt=Get-Content -LiteralPath $completed -Raw -Encoding UTF8|ConvertFrom-Json
 if($receipt.Reference -cne $ApprovalReference -or $receipt.ConfigurationSha256 -cne $approval.ConfigurationSha256 -or $receipt.WindowsIdentity -cne $approval.WindowsIdentity){throw 'Existing activation receipt differs; owner must review configuration changes.'}
}else{Assert-StorageSnapshot $checkpoint.Storage}
$context=New-DeploymentContext $repoRoot 'DO_AN_TOT_NGHIEP';$sql=Open-DeploymentConnection $context 'DO_AN_TOT_NGHIEP'
try{Assert-Quiescent $sql;if(-not(Test-Path -LiteralPath $completed)){Assert-DataSnapshot $checkpoint.Tables (Get-ReleaseDataSnapshot $sql) 'SQL changed since the synchronized checkpoint; take a fresh backup first'}}finally{$sql.Dispose()}
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
& dotnet (Join-Path $repoRoot 'artifacts/bin/MainPreparation/release/MainPreparation.dll') --run-approved $active (Join-Path $repoRoot 'artifacts/publish/fixlab10') $ApprovalReference
if($LASTEXITCODE -ne 0){throw 'Approved Production host exited with an error.'}
