# Messinstrument fuer das Experiment: protokolliert Claude-Code-Ereignisse als JSON-Zeilen.
$ErrorActionPreference = 'Stop'
$logDir = if ($env:EXPERIMENT_LOG_DIR) { $env:EXPERIMENT_LOG_DIR } else { Join-Path $env:USERPROFILE 'experiment-protokoll' }
$utf8 = New-Object System.Text.UTF8Encoding $false

try {
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    $raw = [Console]::In.ReadToEnd()
    $e = $raw | ConvertFrom-Json

    $state = $null
    $stateFile = Join-Path $logDir 'state.json'
    if (Test-Path $stateFile) { $state = Get-Content $stateFile -Raw | ConvertFrom-Json }

    $rec = [ordered]@{
        ts      = (Get-Date).ToString('o')
        event   = $e.hook_event_name
        session = $e.session_id
        phase   = $state.phase
        task    = $state.task
    }

    switch ($e.hook_event_name) {
        'UserPromptSubmit' {
            $rec.prompt = $e.prompt
        }
        { $_ -in @('PostToolUse', 'PermissionRequest') } {
            $rec.tool = $e.tool_name
            $ti = $e.tool_input
            $target = $null
            if ($ti.file_path) { $target = $ti.file_path }
            elseif ($ti.path) { $target = $ti.path }
            elseif ($ti.command) { $target = $ti.command }
            $rec.target = $target
            if ($e.tool_name -ne 'Bash' -and $target) {
                $rec.test_file = [bool]($target -match '(^|[\\/])[^\\/]*[Tt]ests?[\\/]')
            }
        }
        'Stop' {
            if ($e.transcript_path -and (Test-Path $e.transcript_path)) {
                $tDir = Join-Path $logDir 'transcripts'
                New-Item -ItemType Directory -Force -Path $tDir | Out-Null
                Copy-Item -LiteralPath $e.transcript_path -Destination (Join-Path $tDir ($e.session_id + '.jsonl')) -Force
            }
        }
    }

    $line = ($rec | ConvertTo-Json -Compress -Depth 5) + "`n"
    [System.IO.File]::AppendAllText((Join-Path $logDir 'protokoll.jsonl'), $line, $utf8)
}
catch {
    try {
        $msg = (Get-Date).ToString('o') + ' ' + $_.Exception.Message + "`n"
        [System.IO.File]::AppendAllText((Join-Path $logDir 'hook-errors.log'), $msg, $utf8)
    } catch { }
}
exit 0