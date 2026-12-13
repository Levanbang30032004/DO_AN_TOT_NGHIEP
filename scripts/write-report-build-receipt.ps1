$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));Set-Location -LiteralPath $repoRoot
$folder=Join-Path $repoRoot '.qa/test-results/report-figures-20261212';[IO.Directory]::CreateDirectory($folder)|Out-Null
$paths=@(& rg --files -g '*.cs' -g '*.cshtml' -g '*.csproj' -g '*.css' -g '*.js' -g '!artifacts/**' -g '!bin/**' -g '!obj/**')
$paths+=@('artifacts/bin/DoAnTotNghiep/release/DoAnTotNghiep.dll','artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll','scripts/start-report-figures.ps1','scripts/stop-report-figures.ps1')
$files=@($paths|Sort-Object -Unique|ForEach-Object{[pscustomobject]@{File=$_;SHA256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash}})
[pscustomobject]@{Stage='REPORT-FIGURES';BuiltUtc=[DateTime]::UtcNow.ToString('o');Files=$files}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $folder 'build-receipt.json') -Encoding UTF8
"Report source/binary receipt: $($files.Count) hashes."
