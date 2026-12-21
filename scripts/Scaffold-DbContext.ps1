<#
.SYNOPSIS
    Regenerates the EF Core entities and StagingDbContext from the database (database first).
.DESCRIPTION
    Workflow: change the SQL in Infrastructure/Database/Schema, run Push-DatabaseSchema.ps1 (-Recreate
    if you changed an existing table), then run this script.
    Entities go to Cigas.AutoSync.Domain/Entities; the context goes to
    Cigas.AutoSync.Infrastructure/Persistence/StagingDbContext.cs. Hand-written code lives in
    StagingDbContext.Custom.cs (partial class) and is not touched.
    Uses the local tools in dotnet-tools.json (dotnet tool restore). Never creates migrations.
.EXAMPLE
    ./scripts/Scaffold-DbContext.ps1
#>
[CmdletBinding()]
param(
    # Defaults to the development database in docker-compose.yml.
    [string] $Connection
)
. "$PSScriptRoot/_Common.ps1"
if (-not $Connection) { $Connection = $ConnectionString }

Assert-Command 'dotnet'
Push-Location $RepoRoot
try {
    Write-Step 'Restoring local dotnet tools'
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    Write-Step 'Scaffolding entities and DbContext'
    $arguments = @(
        'ef', 'dbcontext', 'scaffold', $Connection, 'Npgsql.EntityFrameworkCore.PostgreSQL',
        '--project', 'src/Cigas.AutoSync.Infrastructure',
        '--startup-project', 'src/Cigas.AutoSync.Infrastructure',
        '--context', 'StagingDbContext',
        '--context-dir', 'Persistence',
        '--context-namespace', 'Cigas.AutoSync.Infrastructure.Persistence',
        '--output-dir', '../Cigas.AutoSync.Domain/Entities',
        '--namespace', 'Cigas.AutoSync.Domain.Entities',
        '--schema', 'sync', '--schema', 'cfg', '--schema', 'dash', '--schema', 'audit',
        '--no-onconfiguring', '--force', '--no-build'
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw 'dotnet ef dbcontext scaffold failed.' }

    Write-Step 'Building to check the regenerated code'
    dotnet build (Join-Path $RepoRoot 'Cigas.AutoSync.slnx')
    if ($LASTEXITCODE -ne 0) { throw 'Build failed after scaffolding. Update the hand-written code to match the new entities.' }
}
finally {
    Pop-Location
}
