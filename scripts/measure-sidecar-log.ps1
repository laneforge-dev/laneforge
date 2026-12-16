param(
  [Parameter(Mandatory, Position = 0)][string]$Binary,
  [Parameter(Mandatory)][ValidateSet('old', 'new')][string]$Api,
  [int]$Seconds = 600,
  [string]$Label,
  [string]$Output
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'measure-common.ps1')

$Binary = (Resolve-Path $Binary).Path
if (-not $Output) { $Output = Join-Path $root 'backend\benchmarks\results\sidecar-log-volume.md' }
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (-not $Label) { $Label = if ($Api -eq 'old') { '`pre-69`, `Laneforge.Host`' } else { "``$(& git -C $root branch --show-current)``, ``Laneforge.Server``" } }
$side = if ($Api -eq 'old') { 'before' } else { 'after' }

$work = New-MeasureDirectory
$process = $null
try {
  $bin = Join-Path $work 'bin'
  $repo = Join-Path $work 'repo'
  $dataRoot = Join-Path $work 'data'
  New-Item -ItemType Directory -Force -Path $bin, $repo, $dataRoot | Out-Null
  $fakeClaude = Join-Path $root 'desktop\ui\e2e-real\fixtures\bin\claude'
  $claude = Join-Path $bin 'claude.cmd'
  [System.IO.File]::WriteAllLines($claude, @(
      '@echo off'
      'if "%~1"=="auth" if "%~2"=="status" ('
      '  echo {"loggedIn":true,"authMethod":"claude.ai"}'
      '  exit /b 0'
      ')'
      "sh `"$fakeClaude`" %*"
    ))
  & git -C $repo init -q -b main
  & git -C $repo -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q --allow-empty -m Initial

  $token = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
  $info = New-MeasureProcessInfo $Binary $work $dataRoot $token
  $userHome = Join-Path $work 'home'
  $agents = @{ agents = @{ 'claude-code' = @{ homePath = (Join-Path $userHome '.claude'); executablePath = $claude }; codex = @{ homePath = (Join-Path $userHome '.codex') } } } | ConvertTo-Json -Depth 4
  [System.IO.File]::WriteAllText((Join-Path $dataRoot 'settings\agents.json'), $agents)
  $info.EnvironmentVariables['PATH'] = "$bin;$($info.EnvironmentVariables['PATH'])"
  $info.EnvironmentVariables['USERPROFILE'] = $userHome
  $info.EnvironmentVariables['ClaudeCodeOptions__ExecutablePath'] = $claude

  $errors = [System.Collections.Concurrent.ConcurrentQueue[string]]::new()
  $process = New-Object System.Diagnostics.Process
  $process.StartInfo = $info
  $handler = Register-ObjectEvent -InputObject $process -EventName ErrorDataReceived -MessageData $errors -Action {
    if ($null -ne $EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) }
  }
  $process.Start() | Out-Null
  $process.BeginErrorReadLine()
  $port = $null
  while ($null -ne ($line = $process.StandardOutput.ReadLine())) {
    if ($line -match '^\{"port":([0-9]+)\}') { $port = [int]$Matches[1]; break }
  }
  if (-not $port) { throw "The sidecar exited with $($process.ExitCode) before it was ready." }

  $headers = @{ Authorization = "Bearer $token" }
  $address = "http://127.0.0.1:$port"
  $repository = $null
  foreach ($attempt in 1..300) {
    try {
      $repository = Invoke-RestMethod -Method Post -Uri "$address/api/repos" -Headers $headers -ContentType 'application/json' -Body (@{ path = $repo } | ConvertTo-Json)
      break
    }
    catch { Start-Sleep -Milliseconds 100 }
  }
  if (-not $repository) { throw 'The repository could not be registered.' }

  $started = if ($Api -eq 'old') {
    Invoke-RestMethod -Method Post -Uri "$address/api/agents" -Headers $headers -ContentType 'application/json' -Body (@{ vendor = 'claudeCode'; repositoryId = $repository.id; laneName = 'log-volume'; prompt = 'Summarize the repository.' } | ConvertTo-Json)
  }
  else {
    $lane = Invoke-RestMethod -Method Post -Uri "$address/api/repos/$($repository.id)/lanes" -Headers $headers -ContentType 'application/json' -Body (@{ name = 'log-volume' } | ConvertTo-Json)
    Invoke-RestMethod -Method Post -Uri "$address/api/agents" -Headers $headers -ContentType 'application/json' -Body (@{ agentId = 'claude-code'; laneId = $lane.id; prompt = 'Summarize the repository.' } | ConvertTo-Json)
  }
  if (-not $started.id) { throw "The session did not start: $($started | ConvertTo-Json -Depth 6 -Compress)" }

  Start-Sleep -Seconds $Seconds
  $lines = $errors.Count
  $minutes = [int]($Seconds / 60)

  $measurement = @(
    'title=Sidecar log volume'
    "code=$Label"
    "entry=``scripts/measure-sidecar-log.ps1 -Api $Api``"
    "machine=$(Get-MachineText), Native AOT, default logging configuration."
    "input=one repository and one managed Claude Code session (the deterministic fake ``desktop/ui/e2e-real/fixtures/bin/claude``) started through the API; stderr lines counted for $minutes min after the start."
    "case=Sidecar stderr lines per 10 min, one running agent|$([int]($lines * 600 / $Seconds))|lines"
  )
  Write-MeasurementReport $root $work $measurement $side $Output
}
finally {
  if ($handler) { Unregister-Event -SourceIdentifier $handler.Name -ErrorAction SilentlyContinue }
  if ($process) {
    try { $process.StandardInput.Close() } catch { }
    if (-not $process.WaitForExit(15000)) { $process.Kill(); $process.WaitForExit() }
    $process.Dispose()
  }
  Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $work
}
