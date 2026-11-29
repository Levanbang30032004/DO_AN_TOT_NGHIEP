[CmdletBinding()]
param(
    [ValidateSet('Preflight','Backup','Rehearse','RehearseExisting','Apply','Verify')][string]$Mode='Preflight',
    [string]$Database='DO_AN_TOT_NGHIEP',
    [switch]$AllowBackup,[switch]$AllowRehearsal,[switch]$AllowMainDeployment,
    [switch]$AllowTestDatabaseWrites,[switch]$MaintenanceConfirmed,
    [string]$Confirmation,[string]$BackupDirectory,[string]$BackupManifest,
    [string]$RehearsalDatabase,[string]$RehearsalManifest,[string]$SyntheticStorageDirectory
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'stage3-deployment-common.ps1')
$deployRoot=Split-Path $PSScriptRoot -Parent
$context=New-DeploymentContext $deployRoot $Database
$source=$null; $master=$null
try {
    # Check authorization before opening SQL. Preflight and Verify are read-only.
    Assert-DeploymentAuthorization $Mode $context $PSBoundParameters
    $master=Open-DeploymentConnection $context 'master'
    Assert-LocalDeploymentServer $master
    $source=Open-DeploymentConnection $context $Database
    $identity=Get-DeploymentIdentity $source
    if ($Mode -in @('Preflight','Verify')) {
        Get-DeploymentPreflight $source $master $context | ConvertTo-Json -Depth 6
        if ($Mode -eq 'Verify') { Assert-DeployedSchema $source }
        return
    }
    Assert-Confirmation $Mode $context $identity.Server $Confirmation $RehearsalDatabase
    if ($Mode -eq 'Backup') {
        if (!$BackupDirectory) { throw 'BackupDirectory is required; no default write location.' }
        Assert-Quiescent $source
        $service=Get-DeploymentServiceAccount $master
        if ($SyntheticStorageDirectory) {
            if ($Database -ceq 'DO_AN_TOT_NGHIEP' -or !$AllowTestDatabaseWrites) { throw 'Synthetic storage is allowed only for explicitly authorized synthetic database tests.' }
            $storage=@(@{Label='Synthetic';Path=[IO.Path]::GetFullPath($SyntheticStorageDirectory);Exists=$true})
        } else { $storage=Get-DeploymentStorage $deployRoot }
        $before=Get-DataSnapshot $source
        $schema=Get-SchemaFingerprint $source
        $bytes=[long](Invoke-DeploymentScalar $source 'SELECT SUM(CONVERT(bigint,size))*8192 FROM sys.database_files')
        $storageBytes=Get-StorageBytes $storage
        Assert-FreeSpace $BackupDirectory ($bytes*2+$storageBytes+512MB)
        $run=New-ProtectedDirectory $BackupDirectory ('stage3-'+$Database+'-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')+'-'+[guid]::NewGuid().ToString('N')) $service
        $backup=Join-Path $run 'database.bak'
        if ($backup.Length -gt 259) { throw 'SQL backup physical path exceeds the reviewed 259-character limit.' }
        if (Test-Path -LiteralPath $backup) { throw 'Backup file already exists; never overwrite or append.' }
        Invoke-DeploymentScalar $master ('BACKUP DATABASE '+(Quote-SqlIdentifier $Database)+' TO DISK=@file WITH COPY_ONLY,CHECKSUM,NOINIT,NOFORMAT,STOP_ON_ERROR') @{file=$backup} 1800 | Out-Null
        Invoke-DeploymentScalar $master 'RESTORE VERIFYONLY FROM DISK=@file WITH CHECKSUM,STOP_ON_ERROR' @{file=$backup} 1800 | Out-Null
        $header=Invoke-DeploymentTable $master 'RESTORE HEADERONLY FROM DISK=@file' @{file=$backup}
        if ($header.Rows.Count -ne 1 -or $header.Rows[0].DatabaseName -cne $Database -or !$header.Rows[0].IsCopyOnly -or !$header.Rows[0].HasBackupChecksums) { throw 'Backup header/identity/checksum validation failed.' }
        $files=Copy-DeploymentStorage $storage (Join-Path $run 'storage')
        Assert-Quiescent $source
        Assert-DataSnapshot $before (Get-DataSnapshot $source) 'Source changed during backup'
        if ((Get-SchemaFingerprint $source) -cne $schema) { throw 'Source schema changed during backup.' }
        Assert-StorageSnapshot $files
        $receipt=[ordered]@{Version=1;Kind='Backup';Server=$identity.Server;Database=$Database;CreatedUtc=[DateTime]::UtcNow.ToString('o');Schema=$schema;SqlHash=Get-ApprovedSqlHash;BackupFile=$backup;BackupHash=(Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash;Verified=$true;Snapshot=$before;Storage=$files;DatabaseBytes=$bytes;ServiceAccount=$service}
        $path=Join-Path $run 'backup-manifest.json'
        Write-NewJson $path $receipt
        Write-Output ('PASS: COPY_ONLY/CHECKSUM backup, VERIFYONLY, source and private-file consistency. Manifest: '+$path)
        return
    }
    if (!$BackupManifest) { throw 'BackupManifest is required.' }
    $receipt=Read-BackupReceipt $BackupManifest $context $identity.Server $master
    if ($Mode -eq 'RehearseExisting') {
        if (!$RehearsalDatabase -or $RehearsalDatabase -cnotmatch '^DO_AN_STAGE1_TEST_RESTORE_[A-Z0-9_]{1,85}$' -or !$RehearsalManifest) { throw 'Existing restricted restore and its original receipt are required.' }
        $parent=Get-Content -LiteralPath $RehearsalManifest -Raw -Encoding UTF8 | ConvertFrom-Json
        if (!$parent.Restored -or !$parent.Preserved -or $parent.Server -cne $identity.Server -or $parent.Database -cne $Database -or $parent.RestoreDatabase -cne $RehearsalDatabase -or $parent.BackupHash -cne $receipt.BackupHash) { throw 'Original restore lineage does not match this backup/target.' }
        Assert-Quiescent $source
        Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $source) 'Source changed since backup'
        Assert-StorageSnapshot $receipt.Storage
        $restored=Open-DeploymentConnection $context $RehearsalDatabase
        $report=[ordered]@{Version=1;Kind='Rehearsal';Server=$identity.Server;Database=$Database;RestoreDatabase=$RehearsalDatabase;BackupHash=$receipt.BackupHash;SqlHash=Get-ApprovedSqlHash;Before=$null;After=$null;Restored=$true;Applied=$false;Preserved=$false;ParentReceipt=[IO.Path]::GetFullPath($RehearsalManifest);CreatedUtc=[DateTime]::UtcNow.ToString('o')}
        $reportPath=Join-Path (Split-Path ([IO.Path]::GetFullPath($RehearsalManifest)) -Parent) ('rehearsal-compat-'+[guid]::NewGuid().ToString('N')+'.json')
        try {
            if ((Invoke-DeploymentScalar $restored "SELECT CONVERT(varchar(30),DATABASEPROPERTYEX(DB_NAME(),'UserAccess'))") -cne 'RESTRICTED_USER' -or (Get-OtherSessionCount $restored) -ne 0) { throw 'Existing restored database must be restricted and idle.' }
            $report.Before=Get-SchemaFingerprint $restored
            if ($report.Before -cne $receipt.Schema -or (Get-SchemaFingerprint $source) -cne $receipt.Schema) { throw 'Source/restore schema no longer matches the backup.' }
            $expected=Get-ExpectedDeployedFingerprint $report.Before
            Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $restored) 'Existing restored data differs from backup'
            Apply-ReviewedSql $restored $false
            Assert-DeployedSchema $restored
            if ((Get-SchemaFingerprint $restored) -cne $expected) { throw 'Rehearsal changed to a different supported metadata variant.' }
            Invoke-DeploymentScalar $restored 'DBCC CHECKDB WITH NO_INFOMSGS,ALL_ERRORMSGS' @{} 1800 | Out-Null
            $report.Applied=$true
        } finally {
            try {
                $report.After=Get-SchemaFingerprint $restored
                Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $restored) 'Legacy data changed in compatibility rehearsal'
                Assert-StorageSnapshot $receipt.Storage
                $report.Preserved=$true
            } finally { Write-NewJson $reportPath $report; $restored.Dispose(); Write-Output ('Compatibility rehearsal receipt: '+$reportPath) }
        }
        Write-Output 'PASS: existing restore reused, revised SQL hash verified, expected full metadata, CHECKDB and all legacy data/private files preserved.'
        return
    }
    if ($Mode -eq 'Rehearse') {
        if (!$RehearsalDatabase -or $RehearsalDatabase -cnotmatch '^DO_AN_STAGE1_TEST_RESTORE_[A-Z0-9_]{1,85}$') { throw 'A new restricted restore database name is required.' }
        if ((Invoke-DeploymentScalar $master 'SELECT COUNT(*) FROM sys.databases WHERE name=@name' @{name=$RehearsalDatabase}) -ne 0) { throw 'Restore database already exists; never replace it.' }
        if ((Invoke-DeploymentScalar $master "SELECT IS_SRVROLEMEMBER('sysadmin')") -ne 1) { throw 'Protected rehearsal requires a local sysadmin; no privileges are granted automatically.' }
        $run=Split-Path ([IO.Path]::GetFullPath($BackupManifest)) -Parent
        $filelist=Invoke-DeploymentTable $master 'RESTORE FILELISTONLY FROM DISK=@file' @{file=$receipt.BackupFile}
        $restoreBytes=[long]0
        foreach ($file in $filelist.Rows) { if ($file.Type -notin @('D','L')) { throw 'Only ordinary data/log files are supported; review FILESTREAM separately.' }; $restoreBytes += [long]$file.Size }
        Assert-FreeSpace $run ($restoreBytes+512MB)
        # Physical names do not need to repeat the long logical database name.
        $restoreDirectory=New-ProtectedDirectory $run ('restore-'+[guid]::NewGuid().ToString('N').Substring(0,12)) $receipt.ServiceAccount
        $parameters=@{file=$receipt.BackupFile}; $moves=@(); $number=0
        foreach ($file in $filelist.Rows) {
            $number++; $extension=if($file.Type -eq 'L'){'.ldf'}else{'.mdf'}
            $destination=Join-Path $restoreDirectory ('file'+$number+$extension)
            if ($destination.Length -gt 259) { throw 'SQL restore physical path exceeds the reviewed 259-character limit.' }
            if (Test-Path -LiteralPath $destination) { throw 'Restore file already exists.' }
            $parameters['logical'+$number]=[string]$file.LogicalName; $parameters['destination'+$number]=$destination
            $moves += 'MOVE @logical'+$number+' TO @destination'+$number
        }
        $restored=$null
        $report=[ordered]@{Version=1;Kind='Rehearsal';Server=$identity.Server;Database=$Database;RestoreDatabase=$RehearsalDatabase;BackupHash=$receipt.BackupHash;SqlHash=Get-ApprovedSqlHash;Before=$null;After=$null;Restored=$false;Applied=$false;Preserved=$false;ErrorNumber=$null;CreatedUtc=[DateTime]::UtcNow.ToString('o')}
        $reportPath=Join-Path $restoreDirectory 'rehearsal-manifest.json'
        try {
            # No REPLACE, existing DB, app or worker. Restrict users from recovery onward.
            Invoke-DeploymentScalar $master ('RESTORE DATABASE '+(Quote-SqlIdentifier $RehearsalDatabase)+' FROM DISK=@file WITH FILE=1,CHECKSUM,STOP_ON_ERROR,RECOVERY,RESTRICTED_USER,'+($moves -join ',')) $parameters 1800 | Out-Null
            $report.Restored=$true
            $restored=Open-DeploymentConnection $context $RehearsalDatabase
            if ((Invoke-DeploymentScalar $restored "SELECT CONVERT(varchar(30),DATABASEPROPERTYEX(DB_NAME(),'UserAccess'))") -cne 'RESTRICTED_USER') { throw 'Restored DB is not restricted.' }
            $report.Before=Get-SchemaFingerprint $restored
            if ($report.Before -cne $receipt.Schema) { throw 'Restored schema does not match backup receipt.' }
            Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $restored) 'Backup/restore data mismatch'
            Assert-StorageSnapshot $receipt.Storage
            Invoke-DeploymentScalar $restored 'DBCC CHECKDB WITH NO_INFOMSGS,ALL_ERRORMSGS' @{} 1800 | Out-Null
            Apply-ReviewedSql $restored $false
            Assert-DeployedSchema $restored
            $report.Applied=$true
        } catch {
            $failure=$_.Exception
            while ($failure.InnerException) { $failure=$failure.InnerException }
            if ($failure -is [System.Data.SqlClient.SqlException]) { $report.ErrorNumber=$failure.Number }
            throw
        } finally {
            try {
                if ($restored) {
                    $report.After=Get-SchemaFingerprint $restored
                    Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $restored) 'Legacy data changed in rehearsal'
                    Assert-StorageSnapshot $receipt.Storage
                    $report.Preserved=$true
                }
            } finally {
                Write-NewJson $reportPath $report
                if ($restored) { $restored.Dispose() }
                Write-Output ('Rehearsal receipt (database retained): '+$reportPath)
            }
        }
        Write-Output 'PASS: restricted restore, CHECKDB, approved SQL, 35-table/10-trigger verifier and legacy-data preservation.'
        return
    }
    # Apply never follows another mode automatically against the source/main.
    if (!$RehearsalManifest) { throw 'A successful rehearsal receipt is required for Apply.' }
    $rehearsal=Get-Content -LiteralPath $RehearsalManifest -Raw -Encoding UTF8 | ConvertFrom-Json
    $expected=Get-ExpectedDeployedFingerprint $receipt.Schema
    if ($rehearsal.Kind -cne 'Rehearsal' -or !$rehearsal.Restored -or !$rehearsal.Applied -or !$rehearsal.Preserved -or $rehearsal.Server -cne $identity.Server -or $rehearsal.Database -cne $Database -or $rehearsal.BackupHash -cne $receipt.BackupHash -or $rehearsal.SqlHash -cne (Get-ApprovedSqlHash) -or $rehearsal.Before -cne $receipt.Schema -or $rehearsal.After -cne $expected) { throw 'Rehearsal receipt is not successful or does not match this target/artifact.' }
    Assert-Quiescent $source
    Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $source) 'Source changed since backup; make a fresh backup/rehearsal'
    Assert-StorageSnapshot $receipt.Storage
    if ((Get-SchemaFingerprint $source) -cne $receipt.Schema) { throw 'Source schema changed since backup.' }
    Apply-ReviewedSql $source ($Database -ceq 'DO_AN_TOT_NGHIEP')
    Assert-DeployedSchema $source
    Assert-DataSnapshot $receipt.Snapshot (Get-DataSnapshot $source) 'Legacy data mismatch after Apply'
    Write-Output 'PASS: explicit Apply completed; Stage3 configuration remains unchanged. Keep maintenance until application checks and owner acceptance.'
} finally {
    if ($source) { $source.Dispose() }
    if ($master) { $master.Dispose() }
}
