$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));Set-Location -LiteralPath $taskRoot
if((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.8){throw 'Requires1.8GiB free RAM'}
foreach($driveName in @('C','F')){if((New-Object IO.DriveInfo("${driveName}:\")).AvailableFreeSpace -lt 21GB){throw 'Requires21GiB free disk'}}
if(@(Get-NetTCPConnection -State Listen -LocalPort 5127 -ErrorAction SilentlyContinue).Count){throw '5127 is occupied; no process replaced'}
$folder=Join-Path $taskRoot '.qa/test-results/recruitment-realtime-20261213'
$launcher=Join-Path $folder 'launcher.json'
if(Test-Path -LiteralPath $launcher){$old=Get-Content $launcher -Raw|ConvertFrom-Json;$proc=Get-CimInstance Win32_Process -Filter "ProcessId=$($old.Pid)";if($proc -and $proc.CommandLine -like '*--recruitment-realtime-host*'){throw 'Previous task host still running'}}
$receipt=Get-Content -LiteralPath (Join-Path $folder 'build-receipt.json') -Raw|ConvertFrom-Json
foreach($file in $receipt.Files){if((Get-FileHash -LiteralPath (Join-Path $taskRoot $file.File) -Algorithm SHA256).Hash -ne $file.SHA256){throw ('Source/binary differs: '+$file.File)}}
$assembly=Join-Path $taskRoot 'artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll'
$stamp=[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ');$stdout=Join-Path $folder ('host-'+$stamp+'.stdout.log');$stderr=Join-Path $folder ('host-'+$stamp+'.stderr.log')
$env:DOTNET_gcServer='0';$env:DOTNET_GCHeapHardLimit='0x30000000'
$process=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @($assembly,'--recruitment-realtime-host','--allow-scoped-test-writes','--keep-running') -WorkingDirectory $taskRoot -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
[pscustomobject]@{Pid=$process.Id;Stdout=$stdout;Stderr=$stderr;MainOwned=$false}|ConvertTo-Json|Set-Content -LiteralPath $launcher -Encoding UTF8
$deadline=[DateTime]::UtcNow.AddSeconds(60)
while([DateTime]::UtcNow -lt $deadline){$process.Refresh();if($process.HasExited){Get-Content $stderr -Tail 12;throw 'Task host exited'};try{$status=Invoke-RestMethod http://localhost:5127/_recruitment/status -TimeoutSec 3;if($status.Stage -eq 'RECRUITMENT-REALTIME'){$status|ConvertTo-Json;return}}catch{};Start-Sleep -Milliseconds 300}
throw 'Task host startup timed out; inspect manifest before retry'
