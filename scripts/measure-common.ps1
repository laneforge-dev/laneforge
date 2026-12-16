function New-MeasureDirectory {
  $path = Join-Path ([System.IO.Path]::GetTempPath()) ('laneforge-measure-' + [guid]::NewGuid().ToString('N'))
  New-Item -ItemType Directory -Path $path | Out-Null
  (Get-Item $path).FullName
}

function New-MeasureProcessInfo([string]$Binary, [string]$Work, [string]$DataRoot, [string]$Token) {
  $userHome = Join-Path $Work 'home'
  $claude = Join-Path $userHome '.claude'
  $codex = Join-Path $userHome '.codex'
  $settings = Join-Path $DataRoot 'settings'
  New-Item -ItemType Directory -Force -Path $settings, (Join-Path $claude 'projects'), (Join-Path $codex 'sessions') | Out-Null
  $agents = @{ agents = @{ 'claude-code' = @{ homePath = $claude }; codex = @{ homePath = $codex } } } | ConvertTo-Json -Depth 4
  [System.IO.File]::WriteAllText((Join-Path $settings 'agents.json'), $agents)

  $info = New-Object System.Diagnostics.ProcessStartInfo
  $info.FileName = $Binary
  $info.WorkingDirectory = $Work
  $info.UseShellExecute = $false
  $info.CreateNoWindow = $true
  $info.RedirectStandardInput = $true
  $info.RedirectStandardOutput = $true
  $info.RedirectStandardError = $true
  $variables = @{
    LANEFORGE_TOKEN                             = $Token
    LANEFORGE_DATA_DIR                          = $DataRoot
    LANEFORGE_HOOK_FILE                         = Join-Path $DataRoot 'hook.json'
    StoreOptions__DatabasePath                  = Join-Path $DataRoot 'laneforge.db'
    LaneOptions__WorktreeRoot                   = Join-Path $DataRoot 'worktrees'
    ObservedSessionsOptions__ClaudeHomePath     = $claude
    ObservedSessionsOptions__ClaudeProjectsPath = Join-Path $claude 'projects'
    ObservedSessionsOptions__CodexHomePath      = $codex
    ObservedSessionsOptions__CodexSessionsPath  = Join-Path $codex 'sessions'
  }
  foreach ($name in $variables.Keys) { $info.EnvironmentVariables[$name] = $variables[$name] }
  $info
}

function Start-Sidecar([string]$Binary, [string]$Work, [string]$DataRoot) {
  $token = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
  $process = New-Object System.Diagnostics.Process
  $process.StartInfo = New-MeasureProcessInfo $Binary $Work $DataRoot $token
  $watch = [System.Diagnostics.Stopwatch]::StartNew()
  $process.Start() | Out-Null
  $process.BeginErrorReadLine()
  while ($null -ne ($line = $process.StandardOutput.ReadLine())) {
    if ($line -match '^\{"port":([0-9]+)\}') {
      $elapsed = $watch.Elapsed.TotalMilliseconds
      return [pscustomobject]@{ Process = $process; Port = [int]$Matches[1]; Token = $token; Milliseconds = $elapsed }
    }
  }
  $process.WaitForExit()
  throw "The sidecar exited with $($process.ExitCode) before it was ready."
}

function Stop-Sidecar($Sidecar) {
  $process = $Sidecar.Process
  try { $process.StandardInput.Close() } catch { }
  if (-not $process.WaitForExit(15000)) {
    $process.Kill()
    $process.WaitForExit()
  }
  $process.Dispose()
}

function Get-Percentile([double[]]$Values, [int]$Share) {
  $sorted = @($Values | Sort-Object)
  $value = if ($Share -eq 50 -and $sorted.Count % 2 -eq 0) {
    ($sorted[$sorted.Count / 2 - 1] + $sorted[$sorted.Count / 2]) / 2
  }
  else {
    $sorted[[math]::Ceiling($sorted.Count * $Share / 100) - 1]
  }
  $value.ToString('0.0', [cultureinfo]::InvariantCulture)
}

function Format-Megabytes([long]$Bytes) {
  ($Bytes / 1MB).ToString('0.0', [cultureinfo]::InvariantCulture)
}

function Get-MachineText {
  $processor = (Get-CimInstance Win32_Processor | Select-Object -First 1).Name.Trim()
  "$processor, Windows $([System.Environment]::OSVersion.Version)"
}

function Write-MeasurementReport([string]$Root, [string]$Work, [string[]]$Lines, [string]$Side, [string]$Output) {
  $file = Join-Path $Work 'measurement'
  [System.IO.File]::WriteAllLines($file, $Lines)
  & (Join-Path $Root 'scripts\benchmark.ps1') script-report $file $Side $Output
  if ($LASTEXITCODE -ne 0) { throw 'Writing the result file failed.' }
}
