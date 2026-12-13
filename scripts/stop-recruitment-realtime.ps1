$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$folder=Join-Path $taskRoot '.qa/test-results/recruitment-realtime-20261213'
$state=Get-Content -LiteralPath (Join-Path $folder 'host-manifest.json') -Raw|ConvertFrom-Json
$process=Get-CimInstance Win32_Process -Filter "ProcessId=$($state.Pid)"
if(-not $process){'Recorded task host already stopped';return}
if(-not $process.CommandLine.Contains((Join-Path $taskRoot 'artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll')) -or -not $process.CommandLine.Contains('--recruitment-realtime-host')){throw 'Process differs; no process stopped'}
$ports=@(Get-NetTCPConnection -State Listen -LocalPort 5127 -ErrorAction SilentlyContinue)
if(-not $ports.Count -or @($ports|Where-Object {$_.OwningProcess -ne $state.Pid}).Count){throw 'Port owner differs; no process stopped'}
$stop=[IO.Path]::GetFullPath($state.StopFile)
if(-not $stop.StartsWith($folder+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Stop path escaped task folder'}
[IO.File]::WriteAllText($stop,'Stop verified recruitment realtime host')
$deadline=[DateTime]::UtcNow.AddSeconds(30)
while([DateTime]::UtcNow -lt $deadline){if(-not (Get-Process -Id $state.Pid -ErrorAction SilentlyContinue)){'Verified task host stopped';return};Start-Sleep -Milliseconds 300}
throw 'Task host not stopped yet; no forceful termination attempted'
