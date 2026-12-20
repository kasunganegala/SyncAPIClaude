<#
.SYNOPSIS
    Loads development data (Infrastructure/Database/Seed/*.sql): global agent config, sample offices,
    enrolment codes and one dashboard user per role. The seed files can be run more than once.
.NOTES
    Development credentials are listed at the top of each seed file. Never run this against a shared database.
.EXAMPLE
    ./scripts/Seed-DevelopmentData.ps1
#>
[CmdletBinding()]
param()
. "$PSScriptRoot/_Common.ps1"

Assert-ContainerRunning
Invoke-SqlFolder 'Seed'
Write-Step 'Development data loaded.'
