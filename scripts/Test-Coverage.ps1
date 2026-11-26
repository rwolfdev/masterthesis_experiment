<#
.SYNOPSIS
    Checks the line coverage of one assembly against a threshold.

.DESCRIPTION
    Reads the Cobertura report that coverlet.collector wrote into ResultsDirectory
    (exactly one report is expected) and computes the line coverage of the given
    assembly. A line counts once per source file, even if it appears in several
    classes (e.g. compiler-generated state machines), and is covered if any entry has hits.
    Exits with code 1 if the coverage is below the threshold or the report is missing.

.EXAMPLE
    ./scripts/Test-Coverage.ps1 -ResultsDirectory TestResults/DutyRoster.Domain.Tests -Assembly DutyRoster.Domain -Threshold 80
#>
param(
    [Parameter(Mandatory = $true)] [string] $ResultsDirectory,
    [Parameter(Mandatory = $true)] [string] $Assembly,
    [Parameter(Mandatory = $true)] [double] $Threshold
)

$ErrorActionPreference = 'Stop'

$reports = @(Get-ChildItem -Path $ResultsDirectory -Recurse -Filter 'coverage.cobertura.xml' -ErrorAction SilentlyContinue)
if ($reports.Count -ne 1) {
    Write-Host "::error::Expected exactly one coverage report in '$ResultsDirectory', found $($reports.Count)."
    exit 1
}

[xml] $report = Get-Content -Path $reports[0].FullName -Raw
$package = $report.coverage.packages.package | Where-Object { $_.name -eq $Assembly }
if ($null -eq $package) {
    Write-Host "::error::Assembly '$Assembly' not found in coverage report '$($reports[0].FullName)'."
    exit 1
}

$lines = @{}
foreach ($class in @($package.classes.class)) {
    foreach ($line in @($class.lines.line)) {
        if ($null -eq $line) { continue }
        $key = "$($class.filename):$($line.number)"
        $covered = [int] $line.hits -gt 0
        $lines[$key] = $covered -or ($lines.ContainsKey($key) -and $lines[$key])
    }
}

if ($lines.Count -eq 0) {
    Write-Host "::error::No coverable lines found for '$Assembly'."
    exit 1
}

$coveredCount = @($lines.Values | Where-Object { $_ }).Count
$percent = [math]::Round(100.0 * $coveredCount / $lines.Count, 2)
$message = "Line coverage $Assembly`: $percent % ($coveredCount of $($lines.Count) lines), threshold $Threshold %"

if ($percent -lt $Threshold) {
    Write-Host "::error::$message"
    exit 1
}

Write-Host $message
