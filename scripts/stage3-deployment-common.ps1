# Shared local SQL/backup primitives. Dot-sourcing performs no SQL or file writes.
$script:BaselineFingerprint='0945C7C971EDB32BAB7F2146D8BF38F57D417824E83B022871DF495E3F331ACF'
$script:DeployedFingerprint='084A525DFB4526183E3801AAA50E1F912E3F3CC14DF391C3267A9E3D91756B7B'
$script:MainBaselineFingerprint='63745FD2DB82B684B66C7EF71CBF06505B6E113BEF483119B833C022ADBF6B11'
$script:MainDeployedFingerprint='071268F24CE9F9804B8F538B299EE1F54B50462934AC34280797148BE3C40B64'
$script:Stage3Tables=@('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments')

function Get-ExpectedDeployedFingerprint([string]$Baseline) {
    if ($Baseline -ceq $script:BaselineFingerprint) { return $script:DeployedFingerprint }
    if ($Baseline -ceq $script:MainBaselineFingerprint) { return $script:MainDeployedFingerprint }
    throw 'Full baseline metadata mismatch; no unreviewed metadata variant is allowed.'
}

function New-DeploymentContext([string]$Root,[string]$Database) {
    if ($Database -cne 'DO_AN_TOT_NGHIEP' -and $Database -cnotmatch '^DO_AN_STAGE1_TEST_[A-Z0-9_]{1,90}$') { throw 'Unexpected SQL target.' }
    $settings=Get-Content -LiteralPath (Join-Path $Root 'appsettings.Development.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new($settings.ConnectionStrings.DefaultConnection)
    if ($builder.InitialCatalog -cne 'DO_AN_TOT_NGHIEP' -or !$builder.IntegratedSecurity) { throw 'Expected local main configuration and Windows authentication.' }
    return @{Root=$Root;Database=$Database;DataSource=$builder.DataSource}
}
function Open-DeploymentConnection($Context,[string]$Database) {
    if ($Database -notin @('master',$Context.Database) -and $Database -cnotmatch '^DO_AN_STAGE1_TEST_RESTORE_[A-Z0-9_]{1,85}$') { throw 'Unexpected connection database.' }
    $builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source']=$Context.DataSource; $builder['Initial Catalog']=$Database
    $builder['Integrated Security']=$true; $builder['TrustServerCertificate']=$true
    $builder['Connect Timeout']=10; $builder['Application Name']='Stage3ProtectedDeployment'; $builder['Pooling']=$false
    $connection=[System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    try { $connection.Open(); return $connection } catch { $connection.Dispose(); throw }
}
function Invoke-DeploymentScalar($Connection,[string]$Sql,[hashtable]$Parameters=@{},[int]$Timeout=120) {
    $command=$Connection.CreateCommand(); $command.CommandText=$Sql; $command.CommandTimeout=$Timeout
    foreach ($key in $Parameters.Keys) { [void]$command.Parameters.AddWithValue('@'+$key,$Parameters[$key]) }
    try { return $command.ExecuteScalar() } finally { $command.Dispose() }
}
function Invoke-DeploymentTable($Connection,[string]$Sql,[hashtable]$Parameters=@{}) {
    $command=$Connection.CreateCommand(); $command.CommandText=$Sql; $command.CommandTimeout=120
    foreach ($key in $Parameters.Keys) { [void]$command.Parameters.AddWithValue('@'+$key,$Parameters[$key]) }
    $reader=$null
    try { $reader=$command.ExecuteReader(); $data=[System.Data.DataTable]::new(); $data.Load($reader); return ,$data }
    finally { if ($reader) { $reader.Dispose() }; $command.Dispose() }
}
function Quote-SqlIdentifier([string]$Name) { return '['+$Name.Replace(']',']]')+']' }
function Get-SchemaFingerprint($Connection) { return Invoke-DeploymentScalar $Connection ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'stage3-schema-fingerprint.sql'))) }
function Get-ApprovedSqlHash { return (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot '../database/deployment/20261128_Stage3_APPROVED.sql') -Algorithm SHA256).Hash }
function Get-DeploymentIdentity($Connection) {
    return @{Server=[string](Invoke-DeploymentScalar $Connection "SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))");Database=[string](Invoke-DeploymentScalar $Connection 'SELECT DB_NAME()')}
}
function Assert-LocalDeploymentServer($Master) {
    $machine=Invoke-DeploymentScalar $Master "SELECT CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))"
    if ($machine -ine [Environment]::MachineName) { throw 'This tool handles local SQL/file ACLs only; remote servers require a separate reviewed workflow.' }
}
function Assert-DeploymentAuthorization([string]$Mode,$Context,$Arguments) {
    if ($Mode -in @('Preflight','Verify')) { return }
    if ($Mode -eq 'Backup' -and !$Arguments['AllowBackup']) { throw 'Backup requires AllowBackup.' }
    if ($Mode -in @('Rehearse','RehearseExisting') -and !$Arguments['AllowRehearsal']) { throw 'Restore and rehearsal DDL require AllowRehearsal.' }
    if ($Mode -in @('Backup','Apply') -and !$Arguments['MaintenanceConfirmed']) { throw 'MaintenanceConfirmed is required after stopping/checking writers; the tool never kills sessions.' }
    if ($Mode -eq 'Apply') {
        if ($Context.Database -ceq 'DO_AN_TOT_NGHIEP') {
            if (!$Arguments['AllowMainDeployment']) { throw 'Main Apply requires separate owner approval and AllowMainDeployment.' }
        } elseif (!$Arguments['AllowTestDatabaseWrites']) { throw 'Test Apply requires AllowTestDatabaseWrites.' }
    }
}
function Assert-Confirmation([string]$Mode,$Context,[string]$Server,[string]$Actual,[string]$Restore) {
    $expected=$Mode.ToUpperInvariant()+'|'+$Server+'|'+$Context.Database
    if ($Mode -in @('Rehearse','RehearseExisting')) { $expected += '|'+$Restore }
    if ($Actual -cne $expected) { throw ('Explicit confirmation must match: '+$expected) }
}
function Get-OtherSessionCount($Connection) {
    return Invoke-DeploymentScalar $Connection 'SELECT COUNT(*) FROM sys.dm_exec_sessions s WHERE s.is_user_process=1 AND s.session_id<>@@SPID AND (s.database_id=DB_ID() OR EXISTS(SELECT 1 FROM sys.dm_exec_requests r WHERE r.session_id=s.session_id AND r.database_id=DB_ID()))'
}
function Assert-Quiescent($Connection) {
    if ((Get-OtherSessionCount $Connection) -ne 0) { throw 'Other source database sessions exist; stop writers in the agreed maintenance window.' }
    $hosts=@(Get-CimInstance Win32_Process -ErrorAction Stop | Where-Object { $_.Name -in @('w3wp.exe','iisexpress.exe','DoAnTotNghiep.exe') -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'DoAnTotNghiep') })
    if ($hosts.Count -ne 0) { throw 'An application host may write database/files; stop the identified host before backup/apply.' }
}
function Get-DeploymentPreflight($Connection,$Master,$Context) {
    $identity=Get-DeploymentIdentity $Connection
    $fingerprint=Get-SchemaFingerprint $Connection
    $volumes=Invoke-DeploymentTable $Master 'SELECT DISTINCT v.volume_mount_point,CONVERT(bigint,v.available_bytes) AS available_bytes FROM sys.master_files f CROSS APPLY sys.dm_os_volume_stats(f.database_id,f.file_id) v WHERE f.database_id=DB_ID(@name)' @{name=$Context.Database}
    return [ordered]@{Server=$identity.Server;Database=$identity.Database;SqlVersion=$Connection.ServerVersion;Compatibility=(Invoke-DeploymentScalar $Connection 'SELECT compatibility_level FROM sys.databases WHERE database_id=DB_ID()');State=(Invoke-DeploymentScalar $Connection "SELECT CONVERT(varchar(30),DATABASEPROPERTYEX(DB_NAME(),'Status'))");Schema=$fingerprint;BaselineMatches=($fingerprint -ceq $script:BaselineFingerprint -or $fingerprint -ceq $script:MainBaselineFingerprint);Tables=(Invoke-DeploymentScalar $Connection 'SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0');Triggers=(Invoke-DeploymentScalar $Connection 'SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1');Students=(Invoke-DeploymentScalar $Connection 'SELECT COUNT_BIG(*) FROM dbo.Students');StudentAccounts=(Invoke-DeploymentScalar $Connection "SELECT COUNT_BIG(*) FROM dbo.Users u WHERE EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.RoleId=ur.RoleId WHERE ur.UserId=u.UserId AND r.RoleCode='Student')");OtherSessions=(Get-OtherSessionCount $Connection);DatabaseBytes=(Invoke-DeploymentScalar $Connection 'SELECT SUM(CONVERT(bigint,size))*8192 FROM sys.database_files');Sysadmin=(Invoke-DeploymentScalar $Master "SELECT IS_SRVROLEMEMBER('sysadmin')");BackupPermission=(Invoke-DeploymentScalar $Connection "SELECT HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','BACKUP DATABASE')");MetadataPermission=(Invoke-DeploymentScalar $Connection "SELECT HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION')");CreateDatabasePermission=(Invoke-DeploymentScalar $Master "SELECT HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE')");Volumes=@($volumes.Rows | ForEach-Object { @{Mount=$_.volume_mount_point;AvailableBytes=$_.available_bytes} });ConfirmationServer=$identity.Server}
}
function Get-DeploymentServiceAccount($Master) {
    $account=Invoke-DeploymentScalar $Master "SELECT service_account FROM sys.dm_server_services WHERE process_id=CONVERT(int,SERVERPROPERTY('ProcessID'))"
    if (!$account) { throw 'Cannot determine SQL service account for protected file ACL.' }
    return [string]$account
}
function Assert-FreeSpace([string]$Path,[long]$Required) {
    $absolute=[IO.Path]::GetFullPath($Path)
    if ($absolute.StartsWith('\\')) { throw 'Only local volumes supported.' }
    $drive=[IO.DriveInfo]::new([IO.Path]::GetPathRoot($absolute))
    if (!$drive.IsReady -or $drive.AvailableFreeSpace -lt (20GB+$Required)) { throw 'Insufficient free disk space including the 20 GiB reserve and task estimate; nothing is deleted automatically.' }
}
function New-ProtectedDirectory([string]$Parent,[string]$Name,[string]$Service) {
    $parentPath=[IO.Path]::GetFullPath($Parent)
    if (!(Test-Path -LiteralPath $parentPath -PathType Container)) { throw 'Protected parent directory must already exist.' }
    if ((Get-Item -LiteralPath $parentPath).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Reparse-point backup parent refused.' }
    $path=Join-Path $parentPath $Name
    if (Test-Path -LiteralPath $path) { throw 'Artifact directory already exists; no reuse.' }
    $acl=[System.Security.AccessControl.DirectorySecurity]::new(); $acl.SetAccessRuleProtection($true,$false)
    $user=[System.Security.Principal.WindowsIdentity]::GetCurrent().User
    $identities=@($user,[System.Security.Principal.SecurityIdentifier]::new('S-1-5-18'),[System.Security.Principal.SecurityIdentifier]::new('S-1-5-32-544'),[System.Security.Principal.NTAccount]::new($Service))
    foreach ($principal in $identities) { $acl.AddAccessRule([System.Security.AccessControl.FileSystemAccessRule]::new($principal,'FullControl','ContainerInherit,ObjectInherit','None','Allow')) }
    $directory=[IO.DirectoryInfo]::new($path)
    if ($PSVersionTable.PSEdition -eq 'Core') { [System.IO.FileSystemAclExtensions]::Create($directory,$acl) } else { $directory.Create($acl) }
    if (!(Get-Acl -LiteralPath $path).AreAccessRulesProtected) { throw 'Protected directory ACL was not applied.' }
    return $path
}
function Write-NewJson([string]$Path,$Value) {
    $stream=[IO.File]::Open($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try { $bytes=[Text.Encoding]::UTF8.GetBytes(($Value | ConvertTo-Json -Depth 16)); $stream.Write($bytes,0,$bytes.Length) } finally { $stream.Dispose() }
}
function Get-DeploymentStorage([string]$Root) {
    # Copy App_Data as a whole plus configured external roots. Never print names/content.
    $settings=@(Get-Content -LiteralPath (Join-Path $Root 'appsettings.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
    $settings += Get-Content -LiteralPath (Join-Path $Root 'appsettings.Development.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $paths=[ordered]@{AppData=(Join-Path $Root 'App_Data');Avatars=(Join-Path $Root 'App_Data/Avatars');Internship=(Join-Path $Root 'App_Data/InternshipFiles');Thesis=(Join-Path $Root 'App_Data/ThesisFiles');Keys=(Join-Path $env:LOCALAPPDATA 'ASP.NET/DataProtection-Keys')}
    foreach ($entry in @(@('Account','AvatarDirectory','Avatars'),@('Internship','FileDirectory','Internship'),@('Thesis','FileDirectory','Thesis'),@('Account','DataProtectionKeyDirectory','Keys'))) {
        foreach ($setting in $settings) {
            $section=$setting.PSObject.Properties[$entry[0]]
            if ($section -and $section.Value.PSObject.Properties[$entry[1]]) { $paths[$entry[2]]=[string]$section.Value.PSObject.Properties[$entry[1]].Value }
        }
        $override=[Environment]::GetEnvironmentVariable($entry[0]+'__'+$entry[1])
        if ($override) { $paths[$entry[2]]=$override }
    }
    $result=@(); $included=@()
    # The label named Keys shadows OrderedDictionary.Keys in PowerShell.
    foreach ($label in $paths.psbase.Keys) {
        $path=[string]$paths[$label]
        if (![IO.Path]::IsPathRooted($path)) { $path=Join-Path $Root $path }
        $path=[IO.Path]::GetFullPath($path).TrimEnd('\')
        if ($included | Where-Object { $path.Equals($_,[StringComparison]::OrdinalIgnoreCase) -or $path.StartsWith($_+'\',[StringComparison]::OrdinalIgnoreCase) }) { continue }
        if ($path.StartsWith(([IO.Path]::GetFullPath((Join-Path $Root 'wwwroot'))),[StringComparison]::OrdinalIgnoreCase)) { throw 'Private storage inside wwwroot refused.' }
        $result += @{Label=$label;Path=$path;Exists=(Test-Path -LiteralPath $path -PathType Container)}; $included += $path
    }
    if (!($result | Where-Object { $_.Label -eq 'Keys' -and $_.Exists })) { throw 'DataProtection key directory could not be identified; supply the actual runtime configuration first.' }
    return ,$result
}
function Get-SafeStorageFiles([string]$Root) {
    $all=@(Get-Item -LiteralPath $Root -Force -ErrorAction Stop)+@(Get-ChildItem -LiteralPath $Root -Recurse -Force -ErrorAction Stop)
    if ($all | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) { throw 'Reparse point in private storage refused.' }
    return @($all | Where-Object { !$_.PSIsContainer })
}
function Get-StorageBytes($Storage) {
    $sum=[long]0
    foreach ($root in $Storage) { if ($root.Exists) { foreach ($file in (Get-SafeStorageFiles $root.Path)) { $sum += $file.Length } } }
    return $sum
}
function Copy-DeploymentStorage($Storage,[string]$Destination) {
    [void][IO.Directory]::CreateDirectory($Destination)
    $result=@()
    foreach ($root in $Storage) {
        $target=Join-Path $Destination $root.Label
        if (!$root.Exists) { $result += @{Source=$root.Path;Target=$target;Exists=$false;Files=@()}; continue }
        if ($Destination.StartsWith($root.Path+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Backup destination is inside source storage.' }
        [void][IO.Directory]::CreateDirectory($target)
        $files=@()
        foreach ($file in (Get-SafeStorageFiles $root.Path)) {
            $relative=$file.FullName.Substring($root.Path.Length).TrimStart('\')
            $copy=Join-Path $target $relative
            [void][IO.Directory]::CreateDirectory((Split-Path $copy -Parent))
            $hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            [IO.File]::Copy($file.FullName,$copy,$false)
            if ((Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash -cne $hash) { throw 'Private file copy mismatch.' }
            $files += @{Relative=$relative;Hash=$hash;Length=$file.Length}
        }
        $result += @{Source=$root.Path;Target=$target;Exists=$true;Files=$files}
    }
    return ,$result
}
function Assert-StorageSnapshot($Storage) {
    foreach ($root in $Storage) {
        if (!$root.Exists) { if (Test-Path -LiteralPath $root.Source) { throw 'Previously absent storage changed.' }; continue }
        foreach ($path in @($root.Source,$root.Target)) {
            $files=@(Get-SafeStorageFiles $path)
            if ($files.Count -ne @($root.Files).Count) { throw 'Storage file count changed.' }
            foreach ($file in $root.Files) {
                $actual=Join-Path $path $file.Relative
                if (!(Test-Path -LiteralPath $actual -PathType Leaf) -or (Get-Item -LiteralPath $actual).Length -ne $file.Length -or (Get-FileHash -LiteralPath $actual -Algorithm SHA256).Hash -cne $file.Hash) { throw 'Private storage or DataProtection key mismatch.' }
            }
        }
    }
}
function Get-DataSnapshot($Connection) {
    $tables=Invoke-DeploymentTable $Connection "SELECT t.name AS TableName,STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY c.column_id) AS Columns FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE t.is_ms_shipped=0 AND t.name NOT IN ('TrainingCohorts','TrainingProgramVersions','RoundTrainingScopes','CourseEnrollmentBatches','CourseEnrollments') AND NOT(t.name='Students' AND c.name='TrainingProgramVersionId') GROUP BY t.name ORDER BY t.name"
    $snapshot=@()
    foreach ($table in $tables.Rows) {
        $pk=Invoke-DeploymentScalar $Connection "SELECT STRING_AGG(CONVERT(nvarchar(max),QUOTENAME(c.name)),',') WITHIN GROUP(ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@name) AND i.is_primary_key=1" @{name=('dbo.'+$table.TableName)}
        if (!$pk -or $pk -is [DBNull]) { throw ('Primary key required for deterministic comparison: '+$table.TableName) }
        $name='dbo.'+(Quote-SqlIdentifier $table.TableName)
        # Only aggregate count and SHA256 leave SQL Server, never personal values/per-row hashes.
        $sql='SELECT COUNT_BIG(*) AS Rows,CONVERT(varchar(64),HASHBYTES(''SHA2_256'',CONVERT(nvarchar(max),(SELECT '+$table.Columns+' FROM '+$name+' ORDER BY '+$pk+' FOR JSON PATH,INCLUDE_NULL_VALUES))),2) AS Digest FROM '+$name
        $aggregate=Invoke-DeploymentTable $Connection $sql
        $snapshot += @{Table=[string]$table.TableName;Rows=[long]$aggregate.Rows[0].Rows;Digest=[string]$aggregate.Rows[0].Digest}
    }
    return ,$snapshot
}
function Assert-DataSnapshot($Expected,$Actual,[string]$Message) {
    if (@($Expected).Count -ne @($Actual).Count) { throw ($Message+': legacy table count differs.') }
    foreach ($table in $Expected) {
        $matches=@($Actual | Where-Object { $_.Table -ceq $table.Table })
        if ($matches.Count -ne 1 -or $matches[0].Rows -ne $table.Rows -or $matches[0].Digest -cne $table.Digest) { throw ($Message+': '+$table.Table+' aggregate differs.') }
    }
}
function Read-BackupReceipt([string]$Path,$Context,[string]$Server,$Master) {
    $receipt=Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json
    # Backup binds immutable source/server/schema/data, not a future SQL revision.
    # Apply separately requires a successful rehearsal bound to the CURRENT SQL hash and this backup hash.
    if ($receipt.Version -ne 1 -or $receipt.Kind -cne 'Backup' -or !$receipt.Verified -or $receipt.Database -cne $Context.Database -or $receipt.Server -cne $Server) { throw 'Backup receipt does not match source/server.' }
    if (!(Test-Path -LiteralPath $receipt.BackupFile -PathType Leaf) -or (Get-FileHash -LiteralPath $receipt.BackupFile -Algorithm SHA256).Hash -cne $receipt.BackupHash) { throw 'Backup file missing or changed.' }
    Invoke-DeploymentScalar $Master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$receipt.BackupFile} 1800 | Out-Null
    return $receipt
}
function Apply-ReviewedSql($Connection,[bool]$Main) {
    Get-ExpectedDeployedFingerprint (Get-SchemaFingerprint $Connection) | Out-Null
    $sql=[IO.File]::ReadAllText((Join-Path $PSScriptRoot '../database/deployment/20261128_Stage3_APPROVED.sql'))
    if (([regex]::Matches($sql,'DECLARE @ApplyReviewedDraft bit = 0;')).Count -ne 1 -or ([regex]::Matches($sql,'DECLARE @AllowMainDeployment bit = 0;')).Count -ne 1) { throw 'SQL opt-in declarations changed; review tool compatibility.' }
    $sql=$sql.Replace('DECLARE @ApplyReviewedDraft bit = 0;','DECLARE @ApplyReviewedDraft bit = 1;')
    if ($Main) { $sql=$sql.Replace('DECLARE @AllowMainDeployment bit = 0;','DECLARE @AllowMainDeployment bit = 1;') }
    Invoke-DeploymentScalar $Connection $sql @{} 300 | Out-Null
}
function Assert-DeployedSchema($Connection) {
    $fingerprint=Get-SchemaFingerprint $Connection
    if ($fingerprint -cne $script:DeployedFingerprint -and $fingerprint -cne $script:MainDeployedFingerprint) { throw 'Deployed metadata mismatch.' }
    foreach ($name in $script:Stage3Tables) { if ((Invoke-DeploymentScalar $Connection ('SELECT COUNT_BIG(*) FROM dbo.'+(Quote-SqlIdentifier $name))) -ne 0) { throw 'New tables must remain empty at initial deployment.' } }
    if ((Invoke-DeploymentScalar $Connection 'SELECT COUNT_BIG(*) FROM dbo.Students WHERE TrainingProgramVersionId IS NOT NULL') -ne 0) { throw 'Unexpected automatic student mapping.' }
}
