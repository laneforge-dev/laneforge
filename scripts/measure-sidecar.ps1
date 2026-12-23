param(
  [Parameter(Mandatory, Position = 0)][string]$Binary,
  [Parameter(Mandatory)][ValidateSet('old', 'new')][string]$Api,
  [int]$Runs = 10,
  [int]$IdleSeconds = 60,
  [string]$Label,
  [string]$Output
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'measure-common.ps1')

$Binary = (Resolve-Path $Binary).Path
if (-not $Output) { $Output = Join-Path $root 'backend\benchmarks\results\sidecar-startup-memory.md' }
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (-not $Label) { $Label = if ($Api -eq 'old') { '`pre-69`, `Laneforge.Host`' } else { "``$(& git -C $root branch --show-current)``, ``Laneforge.Server``" } }
$side = if ($Api -eq 'old') { 'before' } else { 'after' }

$fixture = Join-Path $root 'backend\benchmarks\fixtures\observed\claude-20mb.jsonl'
if (-not (Test-Path $fixture)) {
  & (Join-Path $PSScriptRoot 'benchmark.ps1') fixtures
  if ($LASTEXITCODE -ne 0) { throw 'Writing the fixtures failed.' }
}

$work = New-MeasureDirectory
$sidecar = $null
try {
  $repo = Join-Path $work 'repo'
  $projects = Join-Path $work 'home\.claude\projects\-repo'
  New-Item -ItemType Directory -Force -Path $repo, $projects | Out-Null
  & git -C $repo init -q -b main
  & git -C $repo -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q --allow-empty -m Initial
  $session = '00000000-0000-4000-8000-000000000069'
  $cwd = $repo.Replace('\', '\\')
  $transcript = [System.IO.File]::ReadAllText($fixture).Replace('"cwd":"/repo"', "`"cwd`":`"$cwd`"").Replace('"sessionId":"s"', "`"sessionId`":`"$session`"")
  [System.IO.File]::WriteAllText((Join-Path $projects "$session.jsonl"), $transcript)

  Write-Output "Start to port, fresh data, $Runs runs..."
  $fresh = foreach ($run in 1..$Runs) {
    $started = Start-Sidecar $Binary $work (Join-Path $work "fresh-$run")
    $started.Milliseconds
    Stop-Sidecar $started
  }

  Write-Output "Memory, $IdleSeconds s idle, then one 20 MB import..."
  $populatedRoot = Join-Path $work 'populated'
  $sidecar = Start-Sidecar $Binary $work $populatedRoot
  Start-Sleep -Seconds $IdleSeconds
  $sidecar.Process.Refresh()
  $idle = $sidecar.Process.WorkingSet64, $sidecar.Process.PrivateMemorySize64
  $headers = @{ Authorization = "Bearer $($sidecar.Token)" }
  $address = "http://127.0.0.1:$($sidecar.Port)"
  Invoke-RestMethod -Method Post -Uri "$address/api/repos" -Headers $headers -ContentType 'application/json' -Body (@{ path = $repo } | ConvertTo-Json) | Out-Null
  $key = if ($Api -eq 'old') { @{ vendor = 'claudeCode'; externalSessionId = $session } } else { @{ agentId = 'claude-code'; externalSessionId = $session } }
  $imported = Invoke-RestMethod -Method Post -Uri "$address/api/session-imports" -Headers $headers -ContentType 'application/json' -Body (@{ sessions = @($key) } | ConvertTo-Json -Depth 4)
  if (@($imported.skipped).Count -ne 0) { throw "The import was skipped: $($imported | ConvertTo-Json -Depth 6 -Compress)" }
  $sidecar.Process.Refresh()
  $afterImport = $sidecar.Process.WorkingSet64, $sidecar.Process.PrivateMemorySize64
  Stop-Sidecar $sidecar
  $sidecar = $null

  Write-Output "Start to port, populated database, $Runs runs..."
  $populated = foreach ($run in 1..$Runs) {
    $started = Start-Sidecar $Binary $work $populatedRoot
    $started.Milliseconds
    Stop-Sidecar $started
  }

  $measurement = @(
    'title=Sidecar startup and memory'
    "code=$Label"
    "entry=``scripts/measure-sidecar.ps1 -Api $Api``"
    "machine=$(Get-MachineText), Native AOT, started on an idle machine."
    "input=$Runs starts per case; working set (RSS) $IdleSeconds s after ready without a UI, and right after importing ``observed/claude-20mb.jsonl`` through the import route. Private memory: $(Format-Megabytes $idle[1]) MB idle, $(Format-Megabytes $afterImport[1]) MB after the import ($side)."
    "case=Start to port, fresh data, median|$(Get-Percentile $fresh 50)|ms"
    "case=Start to port, fresh data, p90|$(Get-Percentile $fresh 90)|ms"
    "case=Start to port, populated database, median|$(Get-Percentile $populated 50)|ms"
    "case=Start to port, populated database, p90|$(Get-Percentile $populated 90)|ms"
    "case=RSS idle|$(Format-Megabytes $idle[0])|MB"
    "case=RSS after a 20 MB import|$(Format-Megabytes $afterImport[0])|MB"
  )
  Write-MeasurementReport $root $work $measurement $side $Output
}
finally {
  if ($sidecar) { Stop-Sidecar $sidecar }
  Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $work
}
