param([Parameter(Mandatory)][string]$Receipt)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
if ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB -lt 1.2) { throw 'Requires 1.2 GiB free RAM for Release.' }
foreach ($drive in 'C','F') { Assert-FreeSpace "${drive}:\" 1GB }
$commit = (& git --no-optional-locks -C $repository rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $commit -cnotmatch '^[0-9a-f]{40}$' -or (& git --no-optional-locks -C $repository status --porcelain)) {
    throw 'Use the reviewed committed source from a clean worktree.'
}
$publish = Join-Path $repository ("artifacts/publish/self-found-" + $commit)
$build = Join-Path $repository 'artifacts'
if ((Test-Path -LiteralPath $publish) -or (Test-Path -LiteralPath $Receipt)) { throw 'Keep any existing release and receipt.' }
for ($folder=$publish;$folder;$folder=[IO.Path]::GetDirectoryName($folder)) {
    if ((Test-Path -LiteralPath $folder) -and (Get-Item -LiteralPath $folder -Force).Attributes.HasFlag([IO.FileAttributes]::ReparsePoint)) {
        throw 'Reparse point in release path.'
    }
}
$project = Join-Path $repository 'DoAnTotNghiep.csproj'
& dotnet restore $project --artifacts-path $build --disable-parallel --ignore-failed-sources -p:NuGetAudit=false
if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
& dotnet publish $project -c Release --no-restore --artifacts-path $build -o $publish --self-contained false -m:1 -p:UseSharedCompilation=false --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'Release publish failed.' }
& node (Join-Path $PSScriptRoot 'verify-publish.cjs') $publish
if ($LASTEXITCODE -ne 0) { throw 'Release privacy inventory failed.' }
$dll = Join-Path $publish 'DoAnTotNghiep.dll'
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion
if (-not $version.EndsWith("+$commit",[StringComparison]::Ordinal)) { throw 'Published binary does not embed the reviewed commit.' }
if ((& git --no-optional-locks -C $repository rev-parse HEAD).Trim() -cne $commit -or
    (& git --no-optional-locks -C $repository status --porcelain)) { throw 'Source changed during Release build.' }
$files = @(Get-SafeStorageFiles $publish | Sort-Object FullName | ForEach-Object {
    @{ File=[IO.Path]::GetRelativePath($publish,$_.FullName); SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash; Bytes=$_.Length }
})
$manifest = @{ Version=1; Commit=$commit; Configuration='Release'; Database='DO_AN_TOT_NGHIEP'; Directory=$publish;
    BinaryHash=(Get-FileHash -LiteralPath $dll).Hash; PrivateInventoryPassed=$true; Files=$files; PublishedUtc=[DateTime]::UtcNow }
Write-NewJson $Receipt $manifest
"Release $commit verified, $($files.Count) files. No host started."
