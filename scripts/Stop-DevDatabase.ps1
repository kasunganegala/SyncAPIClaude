<#
.SYNOPSIS
    Stops the development PostgreSQL container. -RemoveData also deletes the data volume.
.EXAMPLE
    ./scripts/Stop-DevDatabase.ps1 -RemoveData
#>
[CmdletBinding()]
param(
    [switch] $RemoveData
)
. "$PSScriptRoot/_Common.ps1"

Assert-Command 'docker'
$arguments = @('compose', '-f', $ComposeFile, 'down')
if ($RemoveData) { $arguments += '--volumes' }
Write-Step 'Stopping the development database'
Invoke-NativeCommand { docker @arguments }
if ($LASTEXITCODE -ne 0) { throw 'docker compose down failed.' }
