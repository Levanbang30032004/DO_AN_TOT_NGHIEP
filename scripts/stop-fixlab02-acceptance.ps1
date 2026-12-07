$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$folder=Join-Path $repoRoot '.qa/test-results/fixlab02-refinement-20261206'
$state=Get-Content -LiteralPath (Join-Path $folder 'host-manifest.json') -Raw|ConvertFrom-Json
$owned=Get-CimInstance Win32_Process -Filter "ProcessId=$($state.Pid)"
if(-not $owned){'Recorded host is already stopped.';return}
$assembly=Join-Path $repoRoot 'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll'
if(-not $owned.CommandLine.Contains($assembly) -or -not $owned.CommandLine.Contains('--fixlab02-acceptance-host') -or -not $owned.CommandLine.Contains('--keep-running-read-only')){throw 'PID/command line does not match the task manifest; nothing stopped.'}
$ports=@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object {$_.LocalPort -in 5107,5127})
if($ports.Count -eq 0 -or @($ports|Where-Object {$_.OwningProcess -ne $state.Pid}).Count){throw 'Port ownership differs from task manifest; nothing stopped.'}
$stop=[IO.Path]::GetFullPath($state.StopFile)
if(-not $stop.StartsWith([IO.Path]::GetFullPath($folder)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Stop marker escaped the verified task folder.'}
[IO.File]::WriteAllText($stop,'Owner requested graceful stop.')
$deadline=[DateTime]::UtcNow.AddSeconds(30)
while([DateTime]::UtcNow -lt $deadline){if(-not (Get-Process -Id $state.Pid -ErrorAction SilentlyContinue)){ 'Verified acceptance host stopped gracefully.';return };Start-Sleep -Milliseconds 300}
throw 'Graceful stop has not completed; no forceful process termination was attempted.'
