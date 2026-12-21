<#
.SYNOPSIS
    Applies the Staging DB schema (Infrastructure/Database/Schema) to the docker database.
.DESCRIPTION
    The SQL files are the source of truth (database first, no EF migrations). The scripts use
    CREATE ... IF NOT EXISTS, so running them again is safe.
    Order: 001_schemas.sql, then the table folders ("Sync Tables", "Cfg Tables",
    "Dashboard Tables", "Audit Tables"; one file per table, named after the table) in foreign
    key order, so a table is always created after the tables it references, then the other
    root scripts.
    -Recreate drops and recreates the database first, which deletes all data.
.EXAMPLE
    ./scripts/Push-DatabaseSchema.ps1
.EXAMPLE
    ./scripts/Push-DatabaseSchema.ps1 -Recreate
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [switch] $Recreate
)
. "$PSScriptRoot/_Common.ps1"

Assert-ContainerRunning

if ($Recreate -and $PSCmdlet.ShouldProcess($DatabaseName, 'Drop and recreate database')) {
    Write-Step "Recreating database '$DatabaseName'"
    Invoke-Psql -Database 'postgres' -Command "DROP DATABASE IF EXISTS $DatabaseName WITH (FORCE);"
    Invoke-Psql -Database 'postgres' -Command "CREATE DATABASE $DatabaseName;"
}

Invoke-SchemaScripts
Write-Step 'Schema applied.'
