<#
.SYNOPSIS
    Genera un respaldo completo de la base de datos de Inventario CEC y
    elimina los respaldos más antiguos que la retención indicada.

.EXAMPLE
    .\backup-inventario.ps1 -Server "localhost\SQLEXPRESS" -Database InventarioHibrido `
        -BackupDirectory "D:\Respaldos\InventarioHibrido" -RetentionDays 14

.NOTES
    Requiere sqlcmd y permisos BACKUP DATABASE sobre la base de datos.
    La carpeta de respaldos debe ser escribible por la cuenta de servicio de
    SQL Server (no basta con que el usuario que ejecuta el script pueda escribir).
    Se usa CHECKSUM sin COMPRESSION para ser compatible con SQL Server Express.
#>
[CmdletBinding()]
param(
    [string]$Server = 'localhost\SQLEXPRESS',
    [string]$Database = 'InventarioHibrido',
    [string]$BackupDirectory = 'C:\Respaldos\InventarioHibrido',
    [ValidateRange(1, 3650)]
    [int]$RetentionDays = 14
)

$ErrorActionPreference = 'Stop'

function Invoke-SqlCmdChecked {
    param(
        [Parameter(Mandatory)][string]$Query,
        [switch]$ReturnOutput
    )

    $arguments = @('-S', $Server, '-E', '-b', '-r', '1', '-Q', $Query)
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

New-Item -ItemType Directory -Force -Path $BackupDirectory | Out-Null

$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$fileName = "${Database}_${timestamp}.bak"
$filePath = Join-Path -Path $BackupDirectory -ChildPath $fileName
$escapedPath = $filePath.Replace("'", "''")

Write-Host "Respaldando [$Database] en $filePath ..."

Invoke-SqlCmdChecked -Query @"
SET QUOTED_IDENTIFIER ON;
BACKUP DATABASE [$Database]
TO DISK = N'$escapedPath'
WITH INIT, CHECKSUM, STATS = 10;
"@

Invoke-SqlCmdChecked -Query @"
RESTORE VERIFYONLY FROM DISK = N'$escapedPath' WITH CHECKSUM;
"@ | Out-Null

Write-Host 'Respaldo verificado correctamente.'

$limite = (Get-Date).AddDays(-$RetentionDays)
$antiguos = Get-ChildItem -Path $BackupDirectory -Filter "${Database}_*.bak" -File |
    Where-Object { $_.LastWriteTime -lt $limite }

foreach ($archivo in $antiguos) {
    Write-Host "Eliminando respaldo antiguo: $($archivo.FullName)"
    Remove-Item -Path $archivo.FullName -Force
}

Write-Host "Respaldo completado: $filePath"
