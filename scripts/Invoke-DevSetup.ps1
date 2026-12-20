<#
.SYNOPSIS
    One-step developer setup: restores local tools and packages, starts the database, applies the
    schema, loads seed data and builds the solution.
.EXAMPLE
    ./scripts/Invoke-DevSetup.ps1
#>
[CmdletBinding()]
param(
    [switch] $SkipBuild
)
. "$PSScriptRoot/_Common.ps1"

Assert-Command 'dotnet'
Push-Location $RepoRoot
try {
    Write-Step 'Restoring local dotnet tools'
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    & "$PSScriptRoot/Start-DevDatabase.ps1"
    & "$PSScriptRoot/Reset-DevDatabase.ps1"

    if (-not $SkipBuild) {
        Write-Step 'Building the solution'
        dotnet build Cigas.AutoSync.slnx
        if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }
    }
    Write-Step 'Done. Run the Web API with: dotnet run --project src/Cigas.AutoSync.WebApi --launch-profile https'
}
finally {
    Pop-Location
}
