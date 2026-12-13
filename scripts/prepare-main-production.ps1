$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'fixlab10-operations-common.ps1')
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2){throw 'Requires1.2 GiB free RAM; no guard lowered.'}
foreach($driveName in @('C','F')){Assert-FreeSpace "${driveName}:\" 1GB}
$workspace=[IO.Path]::GetFullPath((Join-Path $repoRoot '../..'))
$folder=Join-Path $workspace 'RuntimeMain'
$identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name
if(-not(Test-Path -LiteralPath $folder)){[void](New-ProtectedDirectory $workspace 'RuntimeMain' $identity)}
if(-not(Get-Acl -LiteralPath $folder).AreAccessRulesProtected){throw 'Protected candidate ACL required.'}
if((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse point refused.'}
$candidate=Join-Path $folder 'production.candidate.json'
$readiness=Get-Content -LiteralPath (Join-Path $repoRoot '.qa/test-results/fixlab10/main-readiness.json') -Raw -Encoding UTF8|ConvertFrom-Json
if(-not $readiness.SqlConnected -or -not $readiness.SchemaVerified -or -not $readiness.KeysDecryptable -or $readiness.Database -cne 'DO_AN_TOT_NGHIEP' -or $readiness.Identity -cne $identity){throw 'Main read-only readiness under the exact Windows identity is required.'}
if(-not(Test-Path -LiteralPath $candidate)){
 $local=Get-Content -LiteralPath (Join-Path $repoRoot 'appsettings.Development.json') -Raw -Encoding UTF8|ConvertFrom-Json
 $storage=@($readiness.Storage|ForEach-Object{@{Label=$_.Name;Path=$_.Path;Exists=$_.Exists}})
 $copy=Copy-DeploymentStorage $storage (Join-Path $folder 'storage')
 Assert-StorageSnapshot $copy
 Write-NewJson (Join-Path $folder 'main-storage-sources.json') $copy
 $paths=@{};foreach($item in $readiness.Storage){$paths[$item.Name]=Join-Path (Join-Path $folder 'storage') $item.Name;[IO.Directory]::CreateDirectory($paths[$item.Name])|Out-Null}
 $config=[ordered]@{
  ConnectionStrings=@{DefaultConnection=$local.ConnectionStrings.DefaultConnection};AllowedHosts='localhost'
  Account=@{PublicBaseUrl='https://localhost:5107';DataProtectionApplicationName=$readiness.ProtectionApplication;DataProtectionKeyDirectory=$readiness.KeyDirectory;AvatarDirectory=$paths.Avatars}
  Stage3=@{Enabled=$true}
  Supervision=@{DraftDirectory=$paths.Supervision;Workflow=@{Enabled=$false;Mode='Production';DeploymentId='fixlab-main-supervision-laptop-20261213-v1';ExpectedServer=$readiness.Server;ExpectedDatabase='DO_AN_TOT_NGHIEP';ExpectedEnvironment='Production';ProtectionApplication=$readiness.ProtectionApplication;ProductionActivation=@{Approved=$false;Reference=''}}}
  Internship=@{FileDirectory=$paths.InternshipFiles;Preferences=@{Enabled=$false;Mode='Production';DeploymentId='fixlab-main-preferences-laptop-20261213-v1';ExpectedServer=$readiness.Server;ExpectedDatabase='DO_AN_TOT_NGHIEP';ExpectedEnvironment='Production';KeyDirectory=(Join-Path $folder 'preference-keys');ProductionActivation=@{Approved=$false;Reference=''}};PreferenceAllocation=@{Enabled=$false}}
  Thesis=@{FileDirectory=$paths.ThesisFiles};Email=@{Provider='Disabled'};Notifications=@{Reminders=@{Enabled=$false}}
  Kestrel=@{Endpoints=@{Https=@{Url='https://localhost:5107';Certificate=@{Path=(Join-Path $folder 'tls/localhost.pfx')}}}}
 }
 Write-NewJson $candidate $config
}
Assert-StorageSnapshot (Get-Content -LiteralPath (Join-Path $folder 'main-storage-sources.json') -Raw -Encoding UTF8|ConvertFrom-Json)
$tool=Join-Path $repoRoot 'artifacts/bin/MainPreparation/release/MainPreparation.dll'
if(-not(Test-Path -LiteralPath $tool)){throw 'Build tests/MainPreparation once into the shared artifacts directory before running preparation.'}
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
& dotnet $tool --prepare $candidate (Join-Path $folder 'prepared.json')
if($LASTEXITCODE -ne 0){throw 'Inactive preparation failed; existing data and configuration remain unchanged.'}
& dotnet $tool --inspect $candidate (Join-Path $repoRoot 'artifacts/publish/fixlab10') (Join-Path $folder 'production-readiness.json')
if($LASTEXITCODE -ne 0){throw 'Candidate read-only readiness failed.'}
"Inactive candidate prepared at $candidate. No configuration was installed, no certificate trusted, no host restarted."
