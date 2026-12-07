$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
$baseline='455ba50e14ab43bee72b81189e307e37b9bd96fc'
git merge-base --is-ancestor $baseline HEAD
if($LASTEXITCODE -ne 0){throw 'Expected refinement baseline is not an ancestor of HEAD.'}
git diff --quiet $baseline -- Areas/Admin/Services/SupervisionBalancer.cs Data Models database Program.cs DoAnTotNghiep.csproj
if($LASTEXITCODE -ne 0){throw 'GPA-01, schema-related files or application startup changed; reconcile before starting.'}
$folder=Join-Path $repoRoot '.qa/test-results/fixlab02-refinement-20261206'
$receipt=Get-Content -LiteralPath (Join-Path $folder 'build-receipt.json') -Raw | ConvertFrom-Json
if($receipt.SourceRevision -ne 'FIXLAB02-R2-20261206'){throw 'Build receipt has an unexpected revision.'}
foreach($item in $receipt.Files){if((Get-FileHash -LiteralPath (Join-Path $repoRoot $item.File) -Algorithm SHA256).Hash -ne $item.SHA256){throw ('Source/binary differs from scoped build receipt: '+$item.File)}}
foreach($driveName in @('C','F')){if((New-Object IO.DriveInfo("${driveName}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires 20 GiB reserve plus 1 GiB estimate on C/F.'}}
$ram=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB
if($ram -lt 1.8){throw ('Two read-only sites need 1.8 GiB available at startup; actual '+[math]::Round($ram,2)+' GiB.')}
if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object {$_.LocalPort -in 5107,5127}).Count){throw '5107 or 5127 is already used; no host is stopped or replaced.'}
$assembly=Join-Path $repoRoot 'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll'
if(-not(Test-Path -LiteralPath $assembly)){throw 'Build the scoped acceptance tool into shared artifacts first.'}
$workspaceRoot=[IO.Path]::GetFullPath((Join-Path $repoRoot '../..'))
$privateFolder=[IO.Path]::GetFullPath((Join-Path $workspaceRoot '.qa/fixlab02-acceptance-20261206'))
if(-not $privateFolder.StartsWith($workspaceRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Private handover path escaped workspace.'}
foreach($parent in @((Join-Path $workspaceRoot '.qa'),$privateFolder)){if((Test-Path -LiteralPath $parent) -and ((Get-Item -LiteralPath $parent -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Private handover path must not be a reparse point.'}}
[IO.Directory]::CreateDirectory($privateFolder)|Out-Null
$security=New-Object Security.AccessControl.DirectorySecurity
$security.SetAccessRuleProtection($true,$false)
$inherit=[Security.AccessControl.InheritanceFlags]'ContainerInherit,ObjectInherit'
foreach($sid in @([Security.Principal.WindowsIdentity]::GetCurrent().User,(New-Object Security.Principal.SecurityIdentifier('S-1-5-18')),(New-Object Security.Principal.SecurityIdentifier('S-1-5-32-544')))){
    $security.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid,'FullControl',$inherit,'None','Allow')))
}
# Reuse an already protected handover directory. Set only its DACL when
# needed; Set-Acl may also request audit privileges unavailable in PowerShell 7.
$currentAcl=Get-Acl -LiteralPath $privateFolder
$allowedSids=@([Security.Principal.WindowsIdentity]::GetCurrent().User.Value,'S-1-5-18','S-1-5-32-544')
$extraAllows=@($currentAcl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])|Where-Object {$_.AccessControlType -eq 'Allow' -and $_.IdentityReference.Value -notin $allowedSids})
if(-not $currentAcl.AreAccessRulesProtected -or $extraAllows.Count){[IO.FileSystemAclExtensions]::SetAccessControl([IO.DirectoryInfo]$privateFolder,$security)}
[IO.Directory]::CreateDirectory($folder)|Out-Null
$logId=[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')
$stdout=Join-Path $folder ('host-'+$logId+'.stdout.log');$stderr=Join-Path $folder ('host-'+$logId+'.stderr.log')
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
$process=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @($assembly,'--fixlab02-acceptance-host','--keep-running-read-only') -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
$start=[pscustomobject]@{Pid=$process.Id;Assembly=$assembly;Stdout=$stdout;Stderr=$stderr;RequestedByOwner='Keep running for direct FIXLAB-02 acceptance';ReadOnly=$true}
$start|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $folder 'launcher.json') -Encoding UTF8
$deadline=[DateTime]::UtcNow.AddSeconds(60)
while([DateTime]::UtcNow -lt $deadline){
    $process.Refresh();if($process.HasExited){Get-Content -LiteralPath $stderr -Tail 20;throw 'Read-only acceptance host exited before ready.'}
    $manifest=Join-Path $folder 'host-manifest.json'
    if(Test-Path -LiteralPath $manifest){
        try{$state=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json;if($state.Pid -eq $process.Id){$response=Invoke-RestMethod -Uri 'http://localhost:5107/_acceptance/status' -TimeoutSec 5;if($response.ReadOnly){$start|ConvertTo-Json;return}}}catch{}
    }
    Start-Sleep -Milliseconds 300
}
throw 'Host startup exceeded 60 seconds. Inspect launcher PID/logs; do not replace an unknown process.'
