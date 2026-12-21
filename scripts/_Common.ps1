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

function Invoke-SqlFile([System.IO.FileInfo] $File) {
    $relative = [System.IO.Path]::GetRelativePath($DatabaseFolder, $File.FullName).Replace('\', '/')
    Write-Step "Applying $relative"
    Invoke-Psql -ContainerFile "$ContainerDatabaseFolder/$relative"
}

function Invoke-SqlFolder([string] $SubFolder) {
    $folder = Join-Path $DatabaseFolder $SubFolder
    $files = Get-ChildItem -Path $folder -Filter '*.sql' -File | Sort-Object Name
    if (-not $files) {
        Write-Warning "No .sql files in $folder."
        return
    }
    foreach ($file in $files) {
        Invoke-SqlFile $file
    }
}

# Table folders under Schema, in the order they must run (later folders reference earlier ones,
# for example the cfg tables reference sync.agent_registry). Files inside a folder have no
# dependencies on each other. A folder not listed here runs after these, in name order.
$script:SchemaTableFolders = @('Sync Tables', 'Cfg Tables', 'Dashboard Tables', 'Audit Tables')

# Schema order: 001_schemas.sql first (schemas and sequences), then the table folders
# (one file per table), then the remaining root scripts, which can reference those tables.
function Invoke-SchemaScripts {
    $schemaFolder = Join-Path $DatabaseFolder 'Schema'
    $rootFiles = @(Get-ChildItem -Path $schemaFolder -Filter '*.sql' -File | Sort-Object Name)
    $first = @($rootFiles | Where-Object Name -like '001_*')
    $rest = @($rootFiles | Where-Object Name -notlike '001_*')

    $folders = @(Get-ChildItem -Path $schemaFolder -Directory |
        Sort-Object @{ Expression = { $index = [array]::IndexOf($SchemaTableFolders, $_.Name); if ($index -lt 0) { [int]::MaxValue } else { $index } } }, Name)

    $first | ForEach-Object { Invoke-SqlFile $_ }
    foreach ($tableFolder in $folders) {
        Get-ChildItem -Path $tableFolder.FullName -Filter '*.sql' -File | Sort-Object Name | ForEach-Object { Invoke-SqlFile $_ }
    }
    $rest | ForEach-Object { Invoke-SqlFile $_ }
}
