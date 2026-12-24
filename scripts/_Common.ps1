# Shared settings and helpers for the development scripts. Dot-source it: . "$PSScriptRoot/_Common.ps1"
# The scripts run in Windows PowerShell 5.1 and PowerShell 7: do not use PowerShell 7 syntax (??, ?., ternary, &&)
# or .NET methods that .NET Framework does not have, and keep the .ps1 files ASCII.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RepoRoot        = Split-Path -Parent $PSScriptRoot
$script:ComposeFile     = Join-Path $RepoRoot 'docker-compose.yml'
$script:EnvironmentFile = Join-Path $RepoRoot '.env'

# Reads KEY=value lines from the .env file (# starts a comment; values may be quoted), the same way the apps do.
# Returns a hashtable of the values, which is empty when the file does not exist.
# Used by: this file only, to fill $EnvironmentValues when a script loads it.
function Read-EnvironmentFile([string] $Path) {
    $values = @{}
    if (-not (Test-Path $Path)) { return $values }
    foreach ($raw in Get-Content -Path $Path -Encoding UTF8) {
        $line = $raw.Trim()
        if (-not $line -or $line.StartsWith('#')) { continue }
        if ($line.StartsWith('export ')) { $line = $line.Substring(7).TrimStart() }
        $equals = $line.IndexOf('=')
        if ($equals -lt 1) { continue }
        $key = $line.Substring(0, $equals).Trim()
        $value = $line.Substring($equals + 1).Trim()
        if ($value.Length -ge 2 -and ($value[0] -eq '"' -or $value[0] -eq "'") -and $value[-1] -eq $value[0]) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        elseif ($value.IndexOf(' #') -ge 0) {
            $value = $value.Substring(0, $value.IndexOf(' #')).TrimEnd()
        }
        $values[$key] = $value
    }
    return $values
}

$script:EnvironmentValues = Read-EnvironmentFile $EnvironmentFile

# Returns one setting by name. A real environment variable wins over .env, then the development default.
# Used by: this file only, to set the database host, name, user, password and port below.
function Get-EnvironmentSetting([string] $Name, [string] $Default) {
    $value = [Environment]::GetEnvironmentVariable($Name)
    if (-not $value) { $value = $EnvironmentValues[$Name] }
    if (-not $value) { $value = $Default }
    return $value
}

$script:ContainerName   = 'cigas-staging-db'
$script:DatabaseHost    = Get-EnvironmentSetting 'STAGING_DB_HOST' 'localhost'
$script:DatabaseName    = Get-EnvironmentSetting 'STAGING_DB_NAME' 'stagingdb'
$script:DatabaseUser    = Get-EnvironmentSetting 'STAGING_DB_USER' 'postgres'
$script:DatabasePassword = Get-EnvironmentSetting 'STAGING_DB_PASSWORD' 'postgres'
$script:DatabasePort    = [int] (Get-EnvironmentSetting 'STAGING_DB_PORT' '5432')
$script:DatabaseFolder  = Join-Path $RepoRoot 'src/Cigas.AutoSync.Infrastructure/Database'
$script:ContainerDatabaseFolder = '/database'   # docker-compose mounts the Database folder here
$script:ConnectionString = "Host=$DatabaseHost;Port=$DatabasePort;Database=$DatabaseName;Username=$DatabaseUser;Password=$DatabasePassword"

# Prints a progress message ("==> ...") in cyan, so the steps of a script stand out from the tool output.
# Used by: Invoke-DevSetup, New-EnrolmentCode, Push-DatabaseSchema, Scaffold-DbContext, Seed-DevelopmentData,
# Start-DevDatabase and Stop-DevDatabase, and by Invoke-SqlFile below.
function Write-Step([string] $Message) {
    Write-Host "==> $Message" -ForegroundColor Cyan
}

# Stops the script with a clear error when a program it needs (docker or dotnet) is not installed or not on PATH.
# Used by: Invoke-DevSetup, Invoke-Tests and Scaffold-DbContext (dotnet), Start-DevDatabase and Stop-DevDatabase
# (docker), and by Assert-ContainerRunning below (docker).
function Assert-Command([string] $Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "'$Name' was not found on PATH."
    }
}

# Runs a native command without treating its stderr output as an error. With ErrorActionPreference = Stop,
# Windows PowerShell 5.1 stops at the first stderr line when stderr is redirected (2>$null) or in the ISE, and
# docker and psql write normal progress there. Check $LASTEXITCODE afterwards.
# Used by: Start-DevDatabase and Stop-DevDatabase, and by Assert-ContainerRunning and Invoke-Psql below.
function Invoke-NativeCommand([scriptblock] $ScriptBlock) {
    $ErrorActionPreference = 'Continue'
    & $ScriptBlock
}

# Stops the script when the database container is not running, and says to run Start-DevDatabase.ps1 first.
# Used by: New-EnrolmentCode, Push-DatabaseSchema and Seed-DevelopmentData, before they run any SQL.
function Assert-ContainerRunning {
    Assert-Command 'docker'
    $state = Invoke-NativeCommand { docker inspect -f '{{.State.Running}}' $ContainerName 2>$null }
    if ($LASTEXITCODE -ne 0 -or $state -ne 'true') {
        throw "Container '$ContainerName' is not running. Run scripts/Start-DevDatabase.ps1 first."
    }
}

# Runs SQL with psql inside the database container: either the text in -Command or the file in -ContainerFile
# (a path inside the container). -Database defaults to the development database. Stops at the first SQL error.
# Windows PowerShell 5.1 drops double quotes in native arguments, so do not use them in -Command.
# Used by: New-EnrolmentCode and Push-DatabaseSchema (-Recreate), and by Invoke-SqlFile below.
function Invoke-Psql {
    param(
        [string] $Database = $DatabaseName,
        [string] $Command,
        [string] $ContainerFile
    )
    $arguments = @('exec', '-i', $ContainerName, 'psql', '-U', $DatabaseUser, '-d', $Database, '-v', 'ON_ERROR_STOP=1', '-q')
    if ($Command) { $arguments += @('-c', $Command) }
    if ($ContainerFile) { $arguments += @('-f', $ContainerFile) }
    Invoke-NativeCommand { docker @arguments }
    if ($LASTEXITCODE -ne 0) {
        $source = if ($Command) { $Command } else { $ContainerFile }
        throw "psql failed ($source)."
    }
}

# Applies one .sql file from the Infrastructure/Database folder: prints its name, turns its path on this machine
# into the path inside the container, and runs it with Invoke-Psql.
# Used by: Invoke-SqlFolder and Invoke-SchemaScripts below.
function Invoke-SqlFile([System.IO.FileInfo] $File) {
    $root = [System.IO.Path]::GetFullPath($DatabaseFolder)
    $relative = $File.FullName.Substring($root.Length + 1).Replace('\', '/')
    Write-Step "Applying $relative"
    Invoke-Psql -ContainerFile "$ContainerDatabaseFolder/$relative"
}

# Applies every .sql file directly in a subfolder of Infrastructure/Database, in name order. Shows a warning when
# the folder has none.
# Used by: Seed-DevelopmentData, for the Seed folder.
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

# Table folders under Schema, one file per table named after the table. This list only sets the
# order between tables that do not reference each other; foreign keys decide the rest.
# A folder not listed here comes after these, in name order.
$script:SchemaTableFolders = @('Sync Tables', 'Cfg Tables', 'Dashboard Tables', 'Audit Tables')

# Orders table files so every table is created after the tables its foreign keys reference.
# Each file's table is read from "CREATE TABLE [IF NOT EXISTS] schema.table" and its
# dependencies from "REFERENCES schema.table" (references to tables outside the folders are ignored).
# Stops with an error when a file has no CREATE TABLE or when tables reference each other in a circle.
# Used by: Invoke-SchemaScripts below.
function Get-TableFilesInDependencyOrder([System.IO.FileInfo[]] $Files) {
    $byTable = [ordered]@{}
    $dependencies = @{}
    foreach ($file in $Files) {
        $sql = Get-Content -Path $file.FullName -Raw -Encoding UTF8
        $match = [regex]::Match($sql, '(?i)CREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?([\w]+\.[\w]+)')
        if (-not $match.Success) {
            throw "No CREATE TABLE statement found in $($file.FullName)."
        }
        $table = $match.Groups[1].Value.ToLowerInvariant()
        $byTable[$table] = $file
        $dependencies[$table] = @([regex]::Matches($sql, '(?i)REFERENCES\s+([\w]+\.[\w]+)') |
            ForEach-Object { $_.Groups[1].Value.ToLowerInvariant() } |
            Where-Object { $_ -ne $table } | Select-Object -Unique)
    }

    $ordered = [System.Collections.Generic.List[System.IO.FileInfo]]::new()
    $done = [System.Collections.Generic.HashSet[string]]::new()
    while ($done.Count -lt $byTable.Count) {
        $progress = $false
        foreach ($table in $byTable.Keys) {
            if ($done.Contains($table)) { continue }
            $waiting = @($dependencies[$table] | Where-Object { $byTable.Contains($_) -and -not $done.Contains($_) })
            if ($waiting.Count -eq 0) {
                $ordered.Add($byTable[$table])
                [void] $done.Add($table)
                $progress = $true
                break   # start again from the top so files stay grouped by folder
            }
        }
        if (-not $progress) {
            $left = @($byTable.Keys | Where-Object { -not $done.Contains($_) }) -join ', '
            throw "Circular foreign key references between tables: $left."
        }
    }
    return $ordered
}

# Applies all the SQL in Infrastructure/Database/Schema. Order: 001_schemas.sql first (schemas), then the table
# files in foreign key order, then the remaining root scripts, which can reference those tables.
# Used by: Push-DatabaseSchema (and through it Reset-DevDatabase and Invoke-DevSetup).
function Invoke-SchemaScripts {
    $schemaFolder = Join-Path $DatabaseFolder 'Schema'
    $rootFiles = @(Get-ChildItem -Path $schemaFolder -Filter '*.sql' -File | Sort-Object Name)
    $first = @($rootFiles | Where-Object Name -like '001_*')
    $rest = @($rootFiles | Where-Object Name -notlike '001_*')

    $folders = @(Get-ChildItem -Path $schemaFolder -Directory |
        Sort-Object @{ Expression = { $index = [array]::IndexOf($SchemaTableFolders, $_.Name); if ($index -lt 0) { [int]::MaxValue } else { $index } } }, Name)
    $tableFiles = @(foreach ($tableFolder in $folders) {
        Get-ChildItem -Path $tableFolder.FullName -Filter '*.sql' -File | Sort-Object Name
    })

    $first | ForEach-Object { Invoke-SqlFile $_ }
    if ($tableFiles.Count -gt 0) {
        Get-TableFilesInDependencyOrder $tableFiles | ForEach-Object { Invoke-SqlFile $_ }
    }
    $rest | ForEach-Object { Invoke-SqlFile $_ }
}
