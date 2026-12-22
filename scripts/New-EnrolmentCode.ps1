<#
.SYNOPSIS
    Creates a one-time enrolment code for an office in the development database and prints it.
.DESCRIPTION
    In production, codes are issued through CIGAS Web. Only the SHA-256 hash (lower-case hex of the
    trimmed code) is stored, which is what POST /api/v1/enrol checks.
.EXAMPLE
    ./scripts/New-EnrolmentCode.ps1 -OfficeId SO-COL-012
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^[A-Za-z0-9\-]{1,20}$')] [string] $OfficeId,
    [int] $ValidDays = 7
)
. "$PSScriptRoot/_Common.ps1"

Assert-ContainerRunning

$bytes = [byte[]]::new(9)
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $random.GetBytes($bytes) } finally { $random.Dispose() }
$code = 'ENR-' + [BitConverter]::ToString($bytes).Replace('-', '')

$sha256 = [System.Security.Cryptography.SHA256]::Create()
try { $hashBytes = $sha256.ComputeHash([Text.Encoding]::UTF8.GetBytes($code)) } finally { $sha256.Dispose() }
$hash = [BitConverter]::ToString($hashBytes).Replace('-', '').ToLowerInvariant()

Invoke-Psql -Command "INSERT INTO sync.enrolment_codes (office_id, code_hash, expires_at, created_by) VALUES ('$OfficeId', '$hash', now() + interval '$ValidDays days', 'script:New-EnrolmentCode');"
Write-Step "Enrolment code for $OfficeId (valid $ValidDays days): $code"
