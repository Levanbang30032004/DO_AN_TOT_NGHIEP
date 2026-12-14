$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$runtime=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../RuntimeMain'))
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
function Assert-ActivationResources {
 $available=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
 if($available -lt 1.8){throw ('Chua kich hoat: RAM con '+[math]::Round($available,2)+' GiB; can toi thieu1.8 GiB. Khong ha guard.')}
 foreach($driveName in @('C','F')){Assert-FreeSpace "${driveName}:\" 1GB}
 if(@(Get-NetTCPConnection -State Listen -LocalPort 5107 -ErrorAction SilentlyContinue).Count){throw '5107 dang duoc su dung; khong dung hoac thay phien hien co.'}
}
Assert-ActivationResources
$authorizationPath=Join-Path $runtime 'owner-authorization-received.json'
if(-not(Test-Path -LiteralPath $authorizationPath)){throw 'Chua co can cu phe duyet thuc te cua chu du an.'}
$authorization=Get-Content -LiteralPath $authorizationPath -Raw -Encoding UTF8|ConvertFrom-Json
if(-not $authorization.OwnerApproved -or $authorization.ApprovalCommit -cne '0926ff89b709511d0e90d6e96a425c8d30d3dc39' -or $authorization.Reference -cne 'FIXLAB-10C-OWNER-APPROVAL-0926ff89-20261213'){throw 'Can cu phe duyet khong khop pham vi FIXLAB-10C da xac nhan.'}
if(-not(Get-Acl -LiteralPath $runtime).AreAccessRulesProtected){throw 'RuntimeMain phai co ACL rieng da kiem chung.'}
for($ancestor=$runtime;$ancestor;$ancestor=Split-Path -Parent $ancestor){if((Get-Item -LiteralPath $ancestor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Khong kich hoat qua reparse point.'}}
$lock=$null
try{
 try{$lock=[IO.File]::Open((Join-Path $runtime 'activation.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}catch{throw 'Mot phien khac dang kiem tra/kich hoat. Khong chay trung.'}
 $candidatePath=Join-Path $runtime 'production.candidate.json'
 $config=Get-Content -LiteralPath $candidatePath -Raw -Encoding UTF8|ConvertFrom-Json
 $prepared=Get-Content -LiteralPath (Join-Path $runtime 'prepared.json') -Raw -Encoding UTF8|ConvertFrom-Json
 $identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name
 if($prepared.Identity -cne $identity){throw 'Windows identity khac identity da kiem keys.'}
 if($config.Supervision.Workflow.Mode -cne 'Production' -or $config.Internship.Preferences.Mode -cne 'Production' -or $config.Supervision.Workflow.ExpectedDatabase -cne 'DO_AN_TOT_NGHIEP' -or $config.Internship.Preferences.ExpectedDatabase -cne 'DO_AN_TOT_NGHIEP'){throw 'Chi cho phep Production tren main; khong dung Trial.'}
 if($config.Supervision.Workflow.Enabled -or $config.Internship.Preferences.Enabled -or $config.Internship.PreferenceAllocation.Enabled -or $config.Supervision.Workflow.ProductionActivation.Approved -or $config.Internship.Preferences.ProductionActivation.Approved){throw 'Candidate phai giu nguyen trang thai chuan bi tat.'}
 if($config.Account.PublicBaseUrl -cne 'https://localhost:5107' -or $config.Kestrel.Endpoints.Https.Url -cne 'https://localhost:5107'){throw 'Chi duyet HTTPS localhost5107.'}
 $publish=Join-Path $repoRoot 'artifacts/publish/fixlab10'
 $receipt=Get-Content -LiteralPath (Join-Path $repoRoot '.qa/test-results/fixlab10/publish-receipt.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($receipt.Files.Count -ne 722){throw 'So tep publish khong khop ban722 tep da duyet.'}
 foreach($entry in $receipt.Files){$file=[IO.Path]::GetFullPath((Join-Path $publish $entry.File));if(-not $file.StartsWith($publish+'\',[StringComparison]::OrdinalIgnoreCase) -or (Get-FileHash -LiteralPath $file).Hash -cne $entry.SHA256){throw 'Hash publish khong khop; khong chon binary khac.'}}
 $latestPath=Join-Path $runtime 'latest-backup.json'
 $latest=Get-Content -LiteralPath $latestPath -Raw -Encoding UTF8|ConvertFrom-Json
 $checkpoint=Get-Content -LiteralPath $latest.Checkpoint -Raw -Encoding UTF8|ConvertFrom-Json
 if($checkpoint.Database -cne 'DO_AN_TOT_NGHIEP' -or -not $checkpoint.ChecksumVerified -or (Get-FileHash -LiteralPath $checkpoint.BackupFile).Hash -cne $checkpoint.BackupHash){throw 'Checkpoint main/hash/checksum khong hop le.'}
 Assert-StorageSnapshot $checkpoint.Storage
 $context=New-DeploymentContext $repoRoot 'DO_AN_TOT_NGHIEP'
 if($config.Supervision.Workflow.ExpectedServer -cne $context.DataSource -or $config.Internship.Preferences.ExpectedServer -cne $context.DataSource){throw 'Server khong khop can cu da duyet.'}
 $sql=Open-DeploymentConnection $context 'DO_AN_TOT_NGHIEP'
 try{
  Assert-Quiescent $sql
  $snapshot=Get-ReleaseDataSnapshot $sql
  $changed=@($snapshot|Where-Object{$row=$_;-not @($checkpoint.Tables|Where-Object{$_.Table -eq $row.Table -and $_.Rows -eq $row.Rows -and $_.Digest -eq $row.Digest}).Count})
  $needsBackup=$changed.Count -gt 0 -or $snapshot.Count -ne $checkpoint.Tables.Count
 }finally{$sql.Dispose()}
 if($needsBackup){
  Assert-ActivationResources
  & (Join-Path $PSScriptRoot 'backup-main-activation.ps1') -MaintenanceConfirmed -NewCheckpoint
  $latest=Get-Content -LiteralPath $latestPath -Raw -Encoding UTF8|ConvertFrom-Json
  $checkpoint=Get-Content -LiteralPath $latest.Checkpoint -Raw -Encoding UTF8|ConvertFrom-Json
 }
 $tool=Join-Path $repoRoot 'artifacts/bin/MainPreparation/release/MainPreparation.dll'
 $env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
 & dotnet $tool --inspect $candidatePath $publish (Join-Path $runtime 'activation-preflight.json')
 if($LASTEXITCODE -ne 0){throw 'Production preflight/schema/keys chua dat; chua tao active config.'}
 $preflight=Get-Content -LiteralPath (Join-Path $runtime 'activation-preflight.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if(-not $preflight.ProductionReadiness.SqlConnected -or -not $preflight.ProductionReadiness.SchemaVerified -or -not $preflight.ApplicationKeysDecryptable -or -not $preflight.PreferenceKeysDecryptable -or $preflight.CertificateThumbprint -cne $prepared.CertificateThumbprint -or -not $preflight.ProductionReadiness.SchoolPlanDecryptable){throw 'Dieu kien SQL/keys/certificate/school-plan chua dat.'}
 $cer=Join-Path $runtime 'tls/localhost.cer'
 $certificate=[Security.Cryptography.X509Certificates.X509Certificate2]::new($cer)
 try{if($certificate.Thumbprint -cne $prepared.CertificateThumbprint -or $certificate.NotAfter.ToUniversalTime() -le [DateTime]::UtcNow){throw 'Certificate khong dung thumbprint hoac da het han.'}}finally{$certificate.Dispose()}
 Assert-ActivationResources
 if(-not(Test-Path -LiteralPath ('Cert:\CurrentUser\Root\'+$prepared.CertificateThumbprint))){Import-Certificate -FilePath $cer -CertStoreLocation 'Cert:\CurrentUser\Root'|Out-Null}
 if(-not(Test-Path -LiteralPath ('Cert:\CurrentUser\Root\'+$prepared.CertificateThumbprint))){throw 'Chua trust duoc certificate da duyet; khong bo kiem TLS.'}
 $config.Stage3.Enabled=$true
 $config.Supervision.Workflow.Enabled=$true
 $config.Supervision.Workflow.ProductionActivation.Approved=$true
 $config.Supervision.Workflow.ProductionActivation.Reference=$authorization.Reference
 $config.Internship.Preferences.Enabled=$true
 $config.Internship.Preferences.ProductionActivation.Approved=$true
 $config.Internship.Preferences.ProductionActivation.Reference=$authorization.Reference
 $config.Internship.PreferenceAllocation.Enabled=$true
 $config.Notifications.Reminders.Enabled=$true
 $config.Email.Provider='Disabled'
 $activePath=Join-Path $runtime 'production.active.json'
 $json=$config|ConvertTo-Json -Depth 16
 $bytes=[Text.UTF8Encoding]::new($false).GetBytes($json)
 $hash=[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($bytes)).Replace('-','')
 if(Test-Path -LiteralPath $activePath){if((Get-FileHash -LiteralPath $activePath).Hash -cne $hash){throw 'Active config dang co noi dung khac; khong ghi de.'}}
 else{$stream=[IO.File]::Open($activePath,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None);try{$stream.Write($bytes,0,$bytes.Length);$stream.Flush($true)}finally{$stream.Dispose()}}
 $approvalPath=Join-Path $runtime 'owner-activation-approval.json'
 $approval=@{Approved=$true;Reference=$authorization.Reference;ApprovalCommit=$authorization.ApprovalCommit;ConfigurationSha256=$hash;WindowsIdentity=$identity;OwnerAuthorizationSha256=(Get-FileHash -LiteralPath $authorizationPath).Hash;CheckedUtc=[DateTime]::UtcNow.ToString('o');Checkpoint=$latest.Checkpoint;CertificateThumbprint=$prepared.CertificateThumbprint;KeepHostRunning=$true;ConditionalHandover=$true;FullAcceptanceClaimed=$false}
 if(Test-Path -LiteralPath $approvalPath){$existing=Get-Content -LiteralPath $approvalPath -Raw -Encoding UTF8|ConvertFrom-Json;if(-not $existing.Approved -or $existing.Reference -cne $approval.Reference -or $existing.ConfigurationSha256 -cne $hash -or $existing.WindowsIdentity -cne $identity){throw 'Bien nhan active da co khong khop; khong ghi de.'}}
 else{Write-NewJson $approvalPath $approval}
 'Da tao active config va bien nhan tu phe duyet thuc te, trust dung certificate. Launcher se kiem lai truoc khi mo Production.'
}finally{if($lock){$lock.Dispose()}}
