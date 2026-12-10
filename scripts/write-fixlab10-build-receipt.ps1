$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
$paths=@(& rg --files -g '*.cs' -g '*.cshtml' -g '*.csproj' -g '*.css' -g '*.js' -g '!artifacts/**' -g '!bin/**' -g '!obj/**')
$paths+=@('scripts/check-fixlab10-chrome.cjs','scripts/check-fixlab10-restart.cjs')
$paths+=@(& rg --files scripts -g '*fixlab10*.ps1')
$paths+=@('scripts/verify-publish.cjs','docs/fixlab10.production.example.json','docs/fixlab10-operations.md')
$paths+=@('artifacts/bin/DoAnTotNghiep/release/DoAnTotNghiep.dll','artifacts/bin/Gv03.Checks/release/Gv03.Checks.dll','scripts/start-fixlab10-trial.ps1','scripts/stop-fixlab10-trial.ps1')
$files=@($paths|Sort-Object -Unique|ForEach-Object {[pscustomobject]@{File=$_;SHA256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash}})
[pscustomobject]@{BuiltUtc=[DateTime]::UtcNow.ToString('o');Stage='FIXLAB-10';Files=$files}|ConvertTo-Json -Depth 5|Set-Content '.qa/test-results/fixlab10/build-receipt.json' -Encoding UTF8
"FIXLAB10 build receipt: $($files.Count) source/binary hashes"
