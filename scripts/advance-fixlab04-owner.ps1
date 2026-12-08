$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
$fixture=Get-Content '.qa/test-results/fixlab04/fixture.json' -Raw|ConvertFrom-Json
if(-not $fixture.OwnerRound){throw 'No approved synthetic owner round.'}
if(Test-Path -LiteralPath '.qa/test-results/fixlab04/owner-advanced.json'){throw 'Owner test clock was already advanced; no change made.'}
$receipt=Get-Content '.qa/test-results/fixlab04/build-receipt.json' -Raw|ConvertFrom-Json
foreach($file in $receipt.Files){if((Get-FileHash -LiteralPath $file.File -Algorithm SHA256).Hash -ne $file.SHA256){throw ('Source/binary changed: '+$file.File)}}
# Stop verifies the exact task PID/command line and both ports. SQL is not changed.
& (Join-Path $PSScriptRoot 'stop-fixlab04-trial.ps1')
foreach($name in @('C','F')){if((New-Object IO.DriveInfo("${name}:\")).AvailableFreeSpace -lt 21GB){throw 'Disk reserve guard.'}}
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.8){throw 'Free 1.8 GiB RAM before advancing/restarting the trial.'}
$env:DOTNET_gcServer='0'
& dotnet 'artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll' --fixlab04-owner-advance --allow-test-database-writes
if($LASTEXITCODE -ne 0){throw 'Test clock did not advance; inspect evidence before retry.'}
& (Join-Path $PSScriptRoot 'start-fixlab04-trial.ps1')
