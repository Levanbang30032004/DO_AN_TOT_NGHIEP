$ErrorActionPreference='Stop'
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $repoRoot
$paths=@(& rg --files -g '*.cs' -g '*.cshtml' -g '*.csproj' -g '*.css' -g '*.js' -g '!artifacts/**' -g '!bin/**' -g '!obj/**')
$paths+=@('scripts/check-fixlab09-chrome.cjs','scripts/check-fixlab09-final.cjs')
$paths+=@('artifacts/bin/DoAnTotNghiep/debug/DoAnTotNghiep.dll','artifacts/bin/Gv03.Checks/debug/Gv03.Checks.dll','scripts/start-fixlab09-trial.ps1','scripts/stop-fixlab09-trial.ps1')
$files=@($paths|Sort-Object -Unique|ForEach-Object {[pscustomobject]@{File=$_;SHA256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash}})
[pscustomobject]@{BuiltUtc=[DateTime]::UtcNow.ToString('o');Stage='FIXLAB-09';Files=$files}|ConvertTo-Json -Depth 5|Set-Content '.qa/test-results/fixlab09/build-receipt.json' -Encoding UTF8
"FIXLAB09 build receipt: $($files.Count) source/binary hashes"
