<#
.SYNOPSIS
    Builds the solution and runs dotnet test for every unit test project.
.EXAMPLE
    ./scripts/Invoke-Tests.ps1
#>
[CmdletBinding()]
param()
. "$PSScriptRoot/_Common.ps1"

Assert-Command 'dotnet'
Push-Location $RepoRoot
try {
    dotnet build Cigas.AutoSync.slnx
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }
    dotnet test --solution Cigas.AutoSync.slnx --no-build
    if ($LASTEXITCODE -ne 0) { throw 'dotnet test failed.' }
}
finally {
    Pop-Location
}
