<#
.SYNOPSIS
    Restaura un respaldo de Inventario CEC sobre el servidor indicado.

.DESCRIPTION
    Por seguridad exige -Force para sobrescribir una base existente. Lee los
    nombres lógicos del respaldo y reubica los archivos en la carpeta de datos
    predeterminada de la instancia (o en las rutas indicadas).

.EXAMPLE
    .\restore-inventario.ps1 -BackupFile "D:\Respaldos\InventarioHibrido\InventarioHibrido_20261030_020000.bak" `
        -Server "localhost\SQLEXPRESS" -Database InventarioHibrido -Force

.NOTES
    Requiere sqlcmd y permisos RESTORE DATABASE.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BackupFile,
    [string]$Server = 'localhost\SQLEXPRESS',
    [string]$Database = 'InventarioHibrido',
    [string]$DataFile = '',
    [string]$LogFile = '',
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $BackupFile)) {
    throw "No existe el archivo de respaldo: $BackupFile"
}

function Invoke-SqlCmdChecked {
    param(
        [Parameter(Mandatory)][string]$Query,
        [switch]$ReturnOutput,
        [string]$Separator
    )

    $arguments = @('-S', $Server, '-E', '-b', '-r', '1')
    if ($Separator) {
        $arguments += @('-s', $Separator, '-W')
    }
    $arguments += @('-Q', $Query)

    if ($ReturnOutput) {
        $output = & sqlcmd @arguments
        if ($LASTEXITCODE -ne 0) {
            throw "sqlcmd falló con código $LASTEXITCODE."
        }
        return $output
    }

    & sqlcmd @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "sqlcmd falló con código $LASTEXITCODE."
    }
}

$resolvedBackup = (Resolve-Path -LiteralPath $BackupFile).Path
$escapedBackup = $resolvedBackup.Replace("'", "''")
$escapedDatabase = $Database.Replace(']', ']]')

$existe = Invoke-SqlCmdChecked -ReturnOutput -Query @"
SET NOCOUNT ON;
SELECT CASE WHEN DB_ID(N'$($Database.Replace("'", "''"))') IS NULL THEN 0 ELSE 1 END;
"@

$existeRow = $existe | Where-Object { $_ -match '^\s*[01]\s*$' } | Select-Object -First 1
$dbExists = $existeRow -and $existeRow.Trim() -eq '1'

if ($dbExists -and -not $Force) {
    throw "La base [$Database] ya existe. Use -Force para sobrescribirla."
}

$fileList = Invoke-SqlCmdChecked -ReturnOutput -Separator '|' -Query @"
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
RESTORE FILELISTONLY FROM DISK = N'$escapedBackup';
"@

$rows = $fileList | Where-Object { $_ -match '\|' }
if (-not $rows) {
    throw 'No se pudieron leer los archivos lógicos del respaldo.'
}

$logicalFiles = foreach ($row in $rows) {
    $parts = $row.Split('|')
    [pscustomobject]@{
        LogicalName = $parts[0].Trim()
        PhysicalName = $parts[1].Trim()
        Type = $parts[2].Trim()
    }
}

$dataLogical = ($logicalFiles | Where-Object Type -eq 'D' | Select-Object -First 1).LogicalName
$logLogical = ($logicalFiles | Where-Object Type -eq 'L' | Select-Object -First 1).LogicalName

if (-not $dataLogical -or -not $logLogical) {
    throw 'El respaldo no contiene un archivo de datos y uno de registro reconocibles.'
}

if (-not $DataFile -or -not $LogFile) {
    $serverPaths = Invoke-SqlCmdChecked -ReturnOutput -Query @"
SET NOCOUNT ON;
SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000)) + '|' +
       CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000));
"@

    $pathRow = $serverPaths | Where-Object { $_ -match '\|' } | Select-Object -First 1
    $dataDirectory = $pathRow.Split('|')[0].Trim()
    $logDirectory = $pathRow.Split('|')[1].Trim()

    if (-not $dataDirectory) {
        $dataDirectory = Split-Path -Parent (($logicalFiles | Where-Object Type -eq 'D' | Select-Object -First 1).PhysicalName)
    }
    if (-not $logDirectory) {
        $logDirectory = Split-Path -Parent (($logicalFiles | Where-Object Type -eq 'L' | Select-Object -First 1).PhysicalName)
    }

    if (-not $DataFile) { $DataFile = Join-Path $dataDirectory "$Database.mdf" }
    if (-not $LogFile) { $LogFile = Join-Path $logDirectory "${Database}_log.ldf" }
}

$escapedData = $DataFile.Replace("'", "''")
$escapedLog = $LogFile.Replace("'", "''")

Write-Host "Restaurando [$Database] desde $resolvedBackup ..."
Write-Host "  Datos:     $DataFile"
Write-Host "  Registro:  $LogFile"

$restoreQuery = @"
SET QUOTED_IDENTIFIER ON;
IF DB_ID(N'$($Database.Replace("'", "''"))') IS NOT NULL
BEGIN
    ALTER DATABASE [$escapedDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END
RESTORE DATABASE [$escapedDatabase]
FROM DISK = N'$escapedBackup'
WITH REPLACE,
     MOVE N'$($dataLogical.Replace("'", "''"))' TO N'$escapedData',
     MOVE N'$($logLogical.Replace("'", "''"))' TO N'$escapedLog',
     STATS = 10;
ALTER DATABASE [$escapedDatabase] SET MULTI_USER;
"@

Invoke-SqlCmdChecked -Query $restoreQuery

Write-Host "Restauración completada: [$Database]"
