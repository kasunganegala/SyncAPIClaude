# Shared settings and helpers for the development scripts. Dot-source it: . "$PSScriptRoot/_Common.ps1"
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RepoRoot        = Split-Path -Parent $PSScriptRoot
$script:ComposeFile     = Join-Path $RepoRoot 'docker-compose.yml'
$script:ContainerName   = 'cigas-staging-db'
$script:DatabaseName    = 'cigas_staging'
$script:DatabaseUser    = 'postgres'
$script:DatabasePassword = 'postgres'
$script:DatabasePort    = 5432
$script:DatabaseFolder  = Join-Path $RepoRoot 'src/Cigas.AutoSync.Infrastructure/Database'
$script:ContainerDatabaseFolder = '/database'   # docker-compose mounts the Database folder here
$script:ConnectionString = "Host=localhost;Port=$DatabasePort;Database=$DatabaseName;Username=$DatabaseUser;Password=$DatabasePassword"

function Write-Step([string] $Message) {
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Assert-Command([string] $Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "'$Name' was not found on PATH."
    }
}

function Assert-ContainerRunning {
    Assert-Command 'docker'
    $state = docker inspect -f '{{.State.Running}}' $ContainerName 2>$null
    if ($LASTEXITCODE -ne 0 -or $state -ne 'true') {
        throw "Container '$ContainerName' is not running. Run scripts/Start-DevDatabase.ps1 first."
    }
}

function Invoke-Psql {
    param(
        [string] $Database = $DatabaseName,
        [string] $Command,
        [string] $ContainerFile
    )
    $arguments = @('exec', '-i', $ContainerName, 'psql', '-U', $DatabaseUser, '-d', $Database, '-v', 'ON_ERROR_STOP=1', '-q')
    if ($Command) { $arguments += @('-c', $Command) }
    if ($ContainerFile) { $arguments += @('-f', $ContainerFile) }
    & docker @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "psql failed ($($Command ?? $ContainerFile))."
    }
}

function Invoke-SqlFolder([string] $SubFolder) {
    $folder = Join-Path $DatabaseFolder $SubFolder
    $files = Get-ChildItem -Path $folder -Filter '*.sql' | Sort-Object Name
    if (-not $files) {
        Write-Warning "No .sql files in $folder."
        return
    }
    foreach ($file in $files) {
        Write-Step "Applying $SubFolder/$($file.Name)"
        Invoke-Psql -ContainerFile "$ContainerDatabaseFolder/$SubFolder/$($file.Name)"
    }
}
