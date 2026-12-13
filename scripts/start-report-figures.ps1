$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
foreach($name in @('C','F')){if((New-Object IO.DriveInfo("${name}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires 20 GiB disk reserve plus 1 GiB estimate.'}}
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.8){throw 'Requires 1.8 GiB free RAM before trial host startup.'}
if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object {$_.LocalPort -eq 5127}).Count){throw '5127 is in use; no process is replaced.'}
$previousLauncher=Join-Path $repoRoot '.qa/test-results/report-figures-20261212/launcher.json'
if(Test-Path -LiteralPath $previousLauncher){$previous=Get-Content -LiteralPath $previousLauncher -Raw -Encoding UTF8|ConvertFrom-Json;$oldProcess=Get-CimInstance Win32_Process -Filter "ProcessId=$($previous.Pid)";if($oldProcess -and $oldProcess.CommandLine -like '*--report-figures-host*'){throw 'Previous task host still exists, even if not yet listening; inspect its manifest before starting another.'}}
$folder=Join-Path $repoRoot '.qa/test-results/report-figures-20261212'
$receipt=Get-Content -LiteralPath (Join-Path $folder 'build-receipt.json') -Raw|ConvertFrom-Json
foreach($file in $receipt.Files){if((Get-FileHash -LiteralPath (Join-Path $repoRoot $file.File) -Algorithm SHA256).Hash -ne $file.SHA256){throw ('Source/binary changed since build: '+$file.File)}}
$private=[IO.Path]::GetFullPath((Join-Path $repoRoot '../../.qa/report-figures-20261212'))
$workspace=[IO.Path]::GetFullPath((Join-Path $repoRoot '../..'))
if(-not $private.StartsWith($workspace+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Private handover escaped workspace'}
foreach($path in @((Join-Path $workspace '.qa'),$private)){if((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Private handover contains a reparse point'}}
[IO.Directory]::CreateDirectory($private)|Out-Null
$acl=New-Object Security.AccessControl.DirectorySecurity;$acl.SetAccessRuleProtection($true,$false)
$inherit=[Security.AccessControl.InheritanceFlags]'ContainerInherit,ObjectInherit'
foreach($sid in @([Security.Principal.WindowsIdentity]::GetCurrent().User,(New-Object Security.Principal.SecurityIdentifier('S-1-5-18')),(New-Object Security.Principal.SecurityIdentifier('S-1-5-32-544')))){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid,'FullControl',$inherit,'None','Allow')))}
if($PSVersionTable.PSVersion.Major -ge 6){[IO.FileSystemAclExtensions]::SetAccessControl([IO.DirectoryInfo]$private,$acl)}else{(Get-Item -LiteralPath $private).SetAccessControl($acl)}
$assembly=Join-Path $repoRoot 'artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll'
$stamp=[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ');$stdout=Join-Path $folder ('host-'+$stamp+'.stdout.log');$stderr=Join-Path $folder ('host-'+$stamp+'.stderr.log')
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
$process=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @($assembly,'--report-figures-host','--read-only','--keep-running') -WorkingDirectory $repoRoot -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
[pscustomobject]@{Pid=$process.Id;Assembly=$assembly;Stdout=$stdout;Stderr=$stderr;MainWorkflowEnabled=$false;OwnerApprovedSharedTrial=$true}|ConvertTo-Json|Set-Content (Join-Path $folder 'launcher.json') -Encoding UTF8
$deadline=[DateTime]::UtcNow.AddSeconds(60)
while([DateTime]::UtcNow -lt $deadline){
 $process.Refresh();if($process.HasExited){Get-Content $stderr -Tail 15;throw 'Trial host exited before ready.'}
 $manifest=Join-Path $folder 'host-manifest.json'
 if(Test-Path -LiteralPath $manifest){try{$state=Get-Content $manifest -Raw|ConvertFrom-Json;if($state.Pid -eq $process.Id){$status=Invoke-RestMethod http://localhost:5127/_acceptance/status -TimeoutSec 5;if($status.Stage -eq "REPORT-FIGURES"){$state|ConvertTo-Json;return}}}catch{}}
 Start-Sleep -Milliseconds 300
}
throw 'Host startup exceeded60 seconds; inspect recorded PID/logs before starting another host.'
