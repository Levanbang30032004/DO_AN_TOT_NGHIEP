$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$folder=Join-Path $repoRoot '.qa/test-results/fixlab03-workflow-20261208'
$state=Get-Content (Join-Path $folder 'host-manifest.json') -Raw|ConvertFrom-Json
$process=Get-CimInstance Win32_Process -Filter "ProcessId=$($state.Pid)"
if(-not $process){'Recorded trial host is already stopped.';return}
$assembly=Join-Path $repoRoot 'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll'
if(-not $process.CommandLine.Contains($assembly) -or -not $process.CommandLine.Contains('--fixlab03-workflow-host') -or -not $process.CommandLine.Contains('--keep-running')){throw 'PID/command line differs; no process stopped.'}
$ports=@(Get-NetTCPConnection -State Listen|Where-Object {$_.LocalPort -in 5107,5127})
if(@($ports.LocalPort|Sort-Object -Unique).Count -ne 2 -or @($ports|Where-Object {$_.OwningProcess -ne $state.Pid}).Count){throw 'Port ownership differs; no process stopped.'}
$stop=[IO.Path]::GetFullPath($state.StopFile)
if(-not $stop.StartsWith([IO.Path]::GetFullPath($folder)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Stop marker escaped task directory'}
[IO.File]::WriteAllText($stop,'Owner requested stop of verified trial host')
$deadline=[DateTime]::UtcNow.AddSeconds(30)
while([DateTime]::UtcNow -lt $deadline){if(-not (Get-Process -Id $state.Pid -ErrorAction SilentlyContinue)){'Verified trial host stopped.';return};Start-Sleep -Milliseconds 300}
throw 'Host has not stopped yet; no forceful termination attempted.'
