$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$workspace = (Resolve-Path (Join-Path $repository '../..')).Path
$evidence = Join-Path $workspace '.qa/self-found-internship/evidence'
$credentials = Join-Path $evidence 'fixture-private.json'
. (Join-Path $repository 'scripts/stage3-deployment-common.ps1')
. (Join-Path $repository 'scripts/fixlab10-operations-common.ps1')
$database = 'DO_AN_STAGE1_TEST_SELF_FOUND_20261219'
$context = New-DeploymentContext $repository $database
$connection = Open-DeploymentConnection $context $database
try {
    Assert-LocalDeploymentServer $connection
    if ((Get-SchemaFingerprint $connection) -cne '8272AB23F4198DE3E3AF453C7BB53B35AD3DD9CE78DE357252F1605CABAB2835') { throw 'Wrong trial schema.' }
    if ((Test-Path -LiteralPath $credentials) -or (Invoke-DeploymentScalar $connection "SELECT COUNT(*) FROM dbo.Users WHERE Email LIKE 'self-found-%@example.invalid'") -ne 0) {
        throw 'Existing fixture or credentials preserved.'
    }
    [void][IO.Directory]::CreateDirectory($evidence)
    $manifest = Get-ReleaseDataSnapshot $connection
    $watermarks = @{}
    foreach ($record in $manifest) {
        $name = 'dbo.' + (Quote-SqlIdentifier $record.Table)
        $key = Invoke-DeploymentScalar $connection "SELECT COL_NAME(k.object_id,k.column_id) FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id WHERE i.object_id=OBJECT_ID(@table) AND i.is_primary_key=1 AND k.key_ordinal=1" @{ table = $name }
        $max = Invoke-DeploymentScalar $connection ("SELECT MAX(" + (Quote-SqlIdentifier $key) + ") FROM " + $name)
        $watermarks[$record.Table] = @{ Key = $key; Max = if ($max -is [DBNull]) { $null } else { $max } }
    }
    @{ Tables = $manifest; Watermarks = $watermarks; Schema = Get-SchemaFingerprint $connection } |
        ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $evidence 'before-sql.json') -Encoding utf8
    $password = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)) + 'aA1!'
    $salt = [Security.Cryptography.RandomNumberGenerator]::GetBytes(16)
    $keyBytes = [Security.Cryptography.Rfc2898DeriveBytes]::Pbkdf2($password, $salt, 100000, [Security.Cryptography.HashAlgorithmName]::SHA512, 32)
    [byte[]]$header = @(1,0,0,0,2,0,1,134,160,0,0,0,16)
    $hash = [Convert]::ToBase64String($header + $salt + $keyBytes)
    $table = Invoke-DeploymentTable $connection ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'fixture.sql'))) @{ passwordHash = $hash }
    $row = $table.Rows[0]
    $today = Invoke-DeploymentScalar $connection "SELECT CONVERT(char(10),DATEADD(hour,7,SYSUTCDATETIME()),23)"
    @{ RoundId = $row.RoundId; AdminId = $row.AdminId; LecturerId = $row.LecturerId; StudentId = $row.StudentId;
        OtherStudentId = $row.OtherStudentId; Password = $password; Today = $today } |
        ConvertTo-Json | Set-Content -LiteralPath $credentials -Encoding utf8
    Write-Host "Synthetic test round #$($row.RoundId) created. Credentials stored locally only."
} finally { $connection.Dispose() }
