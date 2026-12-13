$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $projectRoot

# Build the exact output used by the IDE, rather than a separate QA artifact.
# Never stop or replace an existing user host from this helper.
$listeners = @(Get-NetTCPConnection -State Listen -LocalPort 5107 -ErrorAction SilentlyContinue)
if ($listeners.Count) {
    $owners = ($listeners.OwningProcess | Sort-Object -Unique) -join ', '
    throw "Stop the website from your IDE before building Debug. Port5107 is owned by PID $owners; no process was stopped."
}
$appPath = Join-Path $projectRoot 'bin/Debug/net10.0/DoAnTotNghiep.exe'
$debugHosts = @(Get-CimInstance Win32_Process -Filter "Name='DoAnTotNghiep.exe'" |
    Where-Object { $_.ExecutablePath -eq $appPath })
if ($debugHosts.Count) {
    throw 'The previous Debug process is still shutting down. Wait for it to exit; no process was stopped.'
}
if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB -lt 1.2) {
    throw 'Requires1.2GiB free RAM before build. No application was closed.'
}
foreach ($driveName in @('C', 'F')) {
    if ((New-Object IO.DriveInfo("${driveName}:\")).AvailableFreeSpace -lt 21GB) {
        throw 'Requires20GiB disk reserve plus1GiB estimate.'
    }
}
$env:DOTNET_gcServer = '0'
& dotnet build (Join-Path $projectRoot 'DoAnTotNghiep.csproj') -c Debug --no-restore -m:1 -p:UseSharedCompilation=false
if ($LASTEXITCODE -ne 0) { throw 'Debug build failed; the website was not started.' }
$assembly = Join-Path $projectRoot 'bin/Debug/net10.0/DoAnTotNghiep.dll'
Get-Item -LiteralPath $assembly | Select-Object FullName, LastWriteTimeUtc, Length
Write-Output 'Debug output is ready. Start the http profile from the IDE. It uses localhost:5107 and the existing Development settings.'
