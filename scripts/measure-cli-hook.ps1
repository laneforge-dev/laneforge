param(
  [Parameter(Mandatory, Position = 0)][string]$Cli,
  [Parameter(Mandatory, Position = 1)][string]$Sidecar,
  [Parameter(Mandatory)][ValidateSet('old', 'new')][string]$Api,
  [int]$Runs = 50,
  [string]$Label,
  [string]$Output
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'measure-common.ps1')

$Cli = (Resolve-Path $Cli).Path
$Sidecar = (Resolve-Path $Sidecar).Path
if (-not $Output) { $Output = Join-Path $root 'backend\benchmarks\results\cli-hook-start.md' }
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$agent = if ($Api -eq 'old') { 'claude' } else { 'claude-code' }
$side = if ($Api -eq 'old') { 'before' } else { 'after' }
if (-not $Label) {
  $branch = if ($Api -eq 'old') { 'pre-69' } else { & git -C $root branch --show-current }
  $Label = "``$branch``, ``laneforge-cli hook $agent session-start``"
}

$work = New-MeasureDirectory
$running = $null
try {
  $dataRoot = Join-Path $work 'data'
  $running = Start-Sidecar $Sidecar $work $dataRoot
  $payload = @{
    hook_event_name = 'SessionStart'
    source          = 'startup'
    session_id      = '00000000-0000-4000-8000-000000000069'
    cwd             = $work
    transcript_path = Join-Path $work 'none.jsonl'
  } | ConvertTo-Json -Compress

  Write-Output "Hook command, $Runs runs..."
  $times = foreach ($run in 0..$Runs) {
    $info = New-MeasureProcessInfo $Cli $work $dataRoot $running.Token
    $info.Arguments = "hook $agent session-start"
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $process = [System.Diagnostics.Process]::Start($info)
    $process.StandardInput.Write($payload)
    $process.StandardInput.Close()
    $process.StandardOutput.ReadToEnd() | Out-Null
    $process.WaitForExit()
    $elapsed = $watch.Elapsed.TotalMilliseconds
    if ($process.ExitCode -ne 0) { throw "The hook exited with $($process.ExitCode): $($process.StandardError.ReadToEnd())" }
    $process.Dispose()
    if ($run -gt 0) { $elapsed }
  }

  $measurement = @(
    'title=Cli hook start'
    "code=$Label"
    "entry=``scripts/measure-cli-hook.ps1 -Api $Api``"
    "machine=$(Get-MachineText), Native AOT, started on an idle machine."
    "input=wall time of one ``hook`` process from start to exit against a running sidecar, $Runs runs after one warm-up run."
    "case=Hook command, median|$(Get-Percentile $times 50)|ms"
    "case=Hook command, p90|$(Get-Percentile $times 90)|ms"
  )
  Write-MeasurementReport $root $work $measurement $side $Output
}
finally {
  if ($running) { Stop-Sidecar $running }
  Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $work
}
