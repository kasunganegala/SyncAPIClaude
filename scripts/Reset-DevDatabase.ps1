<#
.SYNOPSIS
    Drops the development database, applies the schema and loads the seed data.
.EXAMPLE
    ./scripts/Reset-DevDatabase.ps1
#>
[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/_Common.ps1"

& "$PSScriptRoot/Push-DatabaseSchema.ps1" -Recreate -Confirm:$false
& "$PSScriptRoot/Seed-DevelopmentData.ps1"
