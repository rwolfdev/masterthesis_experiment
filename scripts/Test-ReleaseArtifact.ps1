<#
.SYNOPSIS
    Smoke test: checks that the application runs from the release archive.

.DESCRIPTION
    Extracts the archive into an empty temporary directory, starts DutyRoster.Web.exe
    from there (Production environment, configuration from the archive only) and checks:
    - the start page responds,
    - the shift type list shows the seeded on-call shift type (database created via migrations),
    - the generated static assets (Tailwind CSS, AlpineJS) are delivered,
    - the database file was created under App_Data.
    The process is stopped afterwards. Exits with code 1 on any failure.

.EXAMPLE
    ./scripts/Test-ReleaseArtifact.ps1 -ArchivePath artifacts/DutyRoster-1.0.0-win-x64.zip
#>
param(
    [Parameter(Mandatory = $true)] [string] $ArchivePath,
    [int] $Port = 5080,
    [int] $StartupTimeoutSeconds = 60
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$workDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("dutyroster-smoke-" + [guid]::NewGuid())
Expand-Archive -Path $ArchivePath -DestinationPath $workDirectory

$executable = Join-Path $workDirectory 'DutyRoster.Web.exe'
if (-not (Test-Path $executable)) {
    Write-Host "::error::DutyRoster.Web.exe not found in archive '$ArchivePath'."
    exit 1
}

$baseUrl = "http://127.0.0.1:$Port"
$stdoutLog = Join-Path $workDirectory 'smoke-stdout.log'
$stderrLog = Join-Path $workDirectory 'smoke-stderr.log'

# Environment variables are inherited by the started process.
$env:ASPNETCORE_URLS = $baseUrl
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$process = Start-Process -FilePath $executable -WorkingDirectory $workDirectory -PassThru -NoNewWindow `
    -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog

function Get-Page([string] $path) {
    return Invoke-WebRequest -Uri "$baseUrl$path" -UseBasicParsing -TimeoutSec 10
}

function Assert-Page([string] $path, [string] $expectedText) {
    $response = Get-Page $path
    if ($response.StatusCode -ne 200) {
        throw "GET $path returned status $($response.StatusCode)."
    }
    if (-not $response.Content.Contains($expectedText)) {
        throw "GET $path does not contain '$expectedText'."
    }
    Write-Host "OK  GET $path"
}

$failed = $false
try {
    $deadline = (Get-Date).AddSeconds($StartupTimeoutSeconds)
    $started = $false
    $lastError = $null
    while (-not $started -and (Get-Date) -lt $deadline) {
        if ($process.HasExited) {
            throw "Application exited during startup with code $($process.ExitCode)."
        }
        try {
            $null = Get-Page '/'
            $started = $true
        }
        # Any error counts as "not ready yet": the exception type differs between PowerShell
        # versions and type literals such as [System.Net.Http.HttpRequestException] cannot be
        # resolved in Windows PowerShell. The loop is bounded by the deadline and the exit check.
        catch {
            $lastError = $_.Exception.Message
            Start-Sleep -Seconds 1
        }
    }
    if (-not $started) {
        throw "Application did not respond within $StartupTimeoutSeconds seconds. Last error: $lastError"
    }

    Assert-Page '/' 'Willkommen im Dienstplantool'
    Assert-Page '/ShiftTypes' 'Rufdienst'
    # MapStaticAssets answers 200 with an empty body for a missing file, so the content is checked.
    Assert-Page '/css/site.css' 'tailwindcss'
    Assert-Page '/js/alpine.min.js' 'Alpine'

    if (-not (Test-Path (Join-Path $workDirectory 'App_Data/DutyRoster.db'))) {
        throw 'Database file App_Data/DutyRoster.db was not created.'
    }
    Write-Host 'OK  App_Data/DutyRoster.db created'
}
catch {
    $failed = $true
    Write-Host "::error::Smoke test failed: $($_.Exception.Message)"
}
finally {
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit()
    }
}

if ($failed) {
    Write-Host '--- Application output ---'
    Get-Content $stdoutLog, $stderrLog -ErrorAction SilentlyContinue | Write-Host
    exit 1
}

Remove-Item -Path $workDirectory -Recurse -Force
Write-Host 'Smoke test passed.'
