<#
.SYNOPSIS
    Starts the development PostgreSQL container (docker-compose.yml) and waits until it accepts connections.
.EXAMPLE
    ./scripts/Start-DevDatabase.ps1
#>
[CmdletBinding()]
param(
    [int] $TimeoutSeconds = 90
)
. "$PSScriptRoot/_Common.ps1"

Assert-Command 'docker'
Write-Step "Starting container '$ContainerName'"
Invoke-NativeCommand { docker compose -f $ComposeFile up -d }
if ($LASTEXITCODE -ne 0) { throw 'docker compose up failed.' }

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
do {
    Invoke-NativeCommand { docker exec $ContainerName pg_isready -U $DatabaseUser -d $DatabaseName *> $null }
    if ($LASTEXITCODE -eq 0) {
        Write-Step "Database '$DatabaseName' is ready on ${DatabaseHost}:$DatabasePort"
        return
    }
    Start-Sleep -Seconds 2
} while ((Get-Date) -lt $deadline)

throw "Database did not become ready within $TimeoutSeconds seconds."
