param(
  [switch]$Uninstall,
  [switch]$KeepData,
  [switch]$DeleteData,
  [switch]$Help
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$homeDir = [Environment]::GetFolderPath('UserProfile')
$appDir = if ($env:LANEFORGE_APP_DIR) { $env:LANEFORGE_APP_DIR } else { Join-Path $env:LOCALAPPDATA 'Laneforge' }
$binDir = if ($env:LANEFORGE_BIN_DIR) { $env:LANEFORGE_BIN_DIR } else { Join-Path $homeDir '.local\bin' }
$dataDir = if ($env:LANEFORGE_DATA_DIR) { $env:LANEFORGE_DATA_DIR } else { Join-Path $homeDir '.laneforge' }
$rid = 'win-x64'
$cli = Join-Path $binDir 'laneforge-cli.exe'
$claudePluginDir = Join-Path $dataDir 'plugins\claude-code'
$codexPluginDir = Join-Path $dataDir 'plugins\codex'
$pluginId = 'laneforge@laneforge'

function Write-Failure([string]$Message) {
  [Console]::Error.WriteLine($Message)
}

function Assert-SafeDirectory([string]$Label, [string]$Path) {
  $normalized = if ($Path) { $Path.TrimEnd('\', '/') } else { '' }
  $drive = if ($normalized) { [IO.Path]::GetPathRoot($Path).TrimEnd('\', '/') } else { '' }
  if (-not $normalized -or $normalized -eq $drive -or $normalized -eq $homeDir.TrimEnd('\')) {
    Write-Failure "$Label must be a dedicated subdirectory, not '$Path'."
    exit 2
  }
}

Assert-SafeDirectory 'LANEFORGE_APP_DIR' $appDir
Assert-SafeDirectory 'LANEFORGE_BIN_DIR' $binDir
Assert-SafeDirectory 'LANEFORGE_DATA_DIR' $dataDir

function Show-Usage {
  @'
Usage: .\install.ps1 [option]

Builds Laneforge from this repository and installs it for the current user.
If scripts are blocked, run: powershell -ExecutionPolicy Bypass -File .\install.ps1

Options:
  (none)           Install, or update an existing installation
  -Uninstall       Remove the app and the laneforge-cli command, then ask what to do with your data
  -KeepData        With -Uninstall: keep ~\.laneforge without asking
  -DeleteData      With -Uninstall: delete ~\.laneforge without asking
  -Help            Show this help

Installs to:
  %LOCALAPPDATA%\Laneforge           the app, with a Start menu entry and an uninstaller
  ~\.local\bin\laneforge-cli.exe     radar, agent listing and the Claude Code launcher
  ~\.laneforge                       your data (database, agent worktrees), created on first start

If Claude Code or Codex is installed, it also installs the matching Laneforge plugin,
so Laneforge can send messages into sessions you start in a terminal.
'@
}

function Test-Command([string]$Name) {
  [bool](Get-Command $Name -ErrorAction SilentlyContinue)
}

function Get-CodexCommand {
  $command = Get-Command codex -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($command) { $command.Source }
}

function Invoke-Quiet([string]$Command, [string[]]$Arguments) {
  $ErrorActionPreference = 'Continue'
  & $Command @Arguments *> $null
  $LASTEXITCODE -eq 0
}

function Invoke-Step([string]$Description, [scriptblock]$Block) {
  & $Block
  if ($LASTEXITCODE -ne 0) {
    Write-Failure "$Description failed with exit code $LASTEXITCODE."
    exit 1
  }
}

function Read-YesNo([string]$Question) {
  $answer = Read-Host "$Question [y/N]"
  $answer -match '^(y|yes)$'
}

function Test-Interactive {
  [Environment]::UserInteractive -and -not [Console]::IsInputRedirected
}

function Test-AppRunning {
  $prefix = $appDir.TrimEnd('\') + '\'
  [bool](Get-Process -ErrorAction SilentlyContinue | Where-Object {
      $_.Path -and $_.Path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)
    })
}

function Get-VsWhere {
  $installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
  $vswhere = Join-Path $installer 'vswhere.exe'
  if (Test-Path $vswhere) { $vswhere }
}

function Test-Prerequisites {
  $missing = @()
  if (-not (Test-Command git)) { $missing += '  git      https://git-scm.com/download/win' }
  if (-not (Test-Command dotnet)) {
    $missing += '  .NET 10  https://dotnet.microsoft.com/download (SDK 10)'
  }
  elseif (-not ((& dotnet --list-sdks 2>$null) -match '^10\.')) {
    $missing += '  .NET 10  SDK 10 not found (dotnet --list-sdks), https://dotnet.microsoft.com/download'
  }
  if (-not (Test-Command cargo)) { $missing += '  Rust     https://rustup.rs' }
  if (-not (Test-Command node)) { $missing += '  Node.js  https://nodejs.org' }
  if (-not (Test-Command pnpm)) { $missing += '  pnpm     corepack enable pnpm' }

  $vswhere = Get-VsWhere
  $vcTools = if ($vswhere) {
    & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
  }
  if (-not $vcTools) {
    $missing += '  MSVC     Visual Studio Build Tools with "Desktop development with C++", https://visualstudio.microsoft.com/downloads/'
  }

  if ($missing.Count -gt 0) {
    Write-Failure ("Laneforge needs these tools first:`n" + ($missing -join "`n"))
    exit 1
  }

  $installerDir = Split-Path -Parent $vswhere
  if (-not (($env:PATH -split ';') -contains $installerDir)) {
    $env:PATH = "$installerDir;$env:PATH"
  }
}

function Install-File([string]$Source, [string]$Destination) {
  $temporary = "$Destination.new.$PID"
  Copy-Item -Force $Source $temporary
  Move-Item -Force $temporary $Destination
}

function Stop-PluginHooks([string]$PluginDir) {
  $prefix = $PluginDir.TrimEnd('\') + '\'
  Get-Process -Name 'laneforge-cli' -ErrorAction SilentlyContinue | Where-Object {
    $_.Path -and $_.Path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)
  } | ForEach-Object {
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
    $_.WaitForExit(5000) | Out-Null
  }
}

function Remove-PluginDir([string]$PluginDir) {
  if (-not (Test-Path $PluginDir)) { return }
  Stop-PluginHooks $PluginDir
  Remove-Item -Recurse -Force $PluginDir
}

function Copy-Plugin([string]$Source, [string]$Destination) {
  Remove-PluginDir $Destination
  New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Destination) | Out-Null
  Copy-Item -Recurse $Source $Destination
  $pluginBin = Join-Path $Destination 'laneforge\bin'
  New-Item -ItemType Directory -Force -Path $pluginBin | Out-Null
  Install-File $cli (Join-Path $pluginBin 'laneforge-cli.exe')
}

function Install-ClaudePlugin {
  Copy-Plugin (Join-Path $root 'plugins\claude-code') $claudePluginDir
  if (-not (Test-Command claude)) {
    Write-Output 'Skipped the Claude Code plugin: the claude command was not found. After installing Claude Code, install the plugin in Laneforge under Settings > Plugins.'
    return
  }

  Invoke-Quiet claude @('plugin', 'marketplace', 'remove', 'laneforge') | Out-Null
  if ((Invoke-Quiet claude @('plugin', 'marketplace', 'add', $claudePluginDir)) -and
    (Invoke-Quiet claude @('plugin', 'install', $pluginId, '--scope', 'user'))) {
    Write-Output 'Installed the Claude Code plugin. Sessions you start from now on can receive messages from Laneforge.'
  }
  else {
    Write-Failure 'Installing the Claude Code plugin failed. Laneforge still works, but terminal sessions stay view only.'
  }
}

function Uninstall-ClaudePlugin {
  if (Test-Command claude) {
    if (Invoke-Quiet claude @('plugin', 'uninstall', $pluginId, '--scope', 'user')) {
      Write-Output 'Removed the Claude Code plugin'
    }
    Invoke-Quiet claude @('plugin', 'marketplace', 'remove', 'laneforge') | Out-Null
  }
  Remove-PluginDir $claudePluginDir
}

function Install-CodexPlugin {
  Copy-Plugin (Join-Path $root 'plugins\codex') $codexPluginDir
  $codex = Get-CodexCommand
  if (-not $codex) {
    Write-Output 'Skipped the Codex plugin: the codex command was not found. After installing Codex, install the plugin in Laneforge under Settings > Plugins.'
    return
  }

  Invoke-Quiet $codex @('plugin', 'remove', $pluginId) | Out-Null
  Invoke-Quiet $codex @('plugin', 'marketplace', 'remove', 'laneforge') | Out-Null
  if ((Invoke-Quiet $codex @('plugin', 'marketplace', 'add', $codexPluginDir)) -and
    (Invoke-Quiet $codex @('plugin', 'add', $pluginId))) {
    if (Invoke-Quiet $cli @('codex', 'trust-hooks', $codex, $root)) {
      Write-Output 'Installed the Codex plugin. Sessions you start from now on can receive messages from Laneforge.'
    }
    else {
      Write-Output 'Installed the Codex plugin. Review and trust the Laneforge hooks with /hooks in Codex.'
    }
  }
  else {
    Write-Failure 'Installing the Codex plugin failed. Laneforge still works, but terminal Codex sessions stay view only.'
  }
}

function Uninstall-CodexPlugin {
  $codex = Get-CodexCommand
  if ($codex) {
    if ((Test-Path $cli) -and -not (Invoke-Quiet $cli @('codex', 'untrust-hooks', $codex, $root))) {
      Write-Output 'Could not remove the Laneforge hook trust entries. Remove them with /hooks in Codex.'
    }
    if (Invoke-Quiet $codex @('plugin', 'remove', $pluginId)) {
      Write-Output 'Removed the Codex plugin'
    }
    Invoke-Quiet $codex @('plugin', 'marketplace', 'remove', 'laneforge') | Out-Null
  }
  Remove-PluginDir $codexPluginDir
}

function Install-App([string]$Setup) {
  $process = Start-Process -FilePath $Setup -ArgumentList "/S /D=$appDir" -Wait -PassThru
  if ($process.ExitCode -ne 0 -or -not (Test-Path (Join-Path $appDir 'uninstall.exe'))) {
    Write-Failure "Installing the app failed (exit code $($process.ExitCode))."
    exit 1
  }
}

function Uninstall-App {
  $uninstaller = Join-Path $appDir 'uninstall.exe'
  if (-not (Test-Path $uninstaller)) { return $false }
  $process = Start-Process -FilePath $uninstaller -ArgumentList "/S _?=$appDir" -Wait -PassThru
  if ($process.ExitCode -ne 0) {
    Write-Failure "The Laneforge uninstaller failed (exit code $($process.ExitCode))."
    exit 1
  }
  if (Test-Path $appDir) { Remove-Item -Recurse -Force $appDir }
  $true
}

function Install-Laneforge {
  if (-not [Environment]::Is64BitOperatingSystem) {
    Write-Failure 'Laneforge needs 64-bit Windows.'
    exit 1
  }

  Test-Prerequisites

  if (Test-AppRunning) {
    Write-Failure 'Laneforge is running. Quit it (tray icon > Quit) and run .\install.ps1 again.'
    exit 1
  }

  if (Test-Path (Join-Path $appDir 'uninstall.exe')) {
    Write-Output "Updating the existing installation in $appDir."
  }
  if (Test-Path $dataDir) {
    Write-Output "Found existing data in $dataDir. Laneforge will keep using it."
  }

  $ui = Join-Path $root 'desktop\ui'

  Write-Output 'Installing UI dependencies...'
  Invoke-Step 'Installing UI dependencies' { & pnpm --dir $ui install --frozen-lockfile }

  Write-Output 'Building the sidecar (Native AOT)...'
  Invoke-Step 'Building the sidecar' { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'scripts\build-sidecar.ps1') -Rid $rid }

  Write-Output 'Building the CLI (Native AOT)...'
  Invoke-Step 'Building the CLI' { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'scripts\build-cli.ps1') -Rid $rid }

  Write-Output 'Building the app...'
  $bundleDir = Join-Path $root 'desktop\shell\target\release\bundle\nsis'
  if (Test-Path $bundleDir) { Remove-Item -Recurse -Force $bundleDir }
  Invoke-Step 'Building the app' { & pnpm --dir $ui tauri build --bundles nsis }

  $setup = Get-ChildItem -Path $bundleDir -Filter '*-setup.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
  if (-not $setup) {
    Write-Failure "The build did not produce an installer in $bundleDir."
    exit 1
  }

  New-Item -ItemType Directory -Force -Path $binDir | Out-Null
  Install-App $setup.FullName
  Install-File (Join-Path $root "artifacts\cli\$rid\laneforge-cli.exe") $cli

  Install-ClaudePlugin
  Install-CodexPlugin

  Write-Output ''
  Write-Output 'Laneforge is installed:'
  Write-Output "  app      $appDir"
  Write-Output "  command  $cli"
  $userPath = [Environment]::GetEnvironmentVariable('PATH', 'User')
  $paths = (($env:PATH, $userPath) -join ';') -split ';' | ForEach-Object { $_.TrimEnd('\') }
  if (-not ($paths -contains $binDir.TrimEnd('\'))) {
    Write-Output ''
    Write-Output "$binDir is not on your PATH. Run this once, then open a new terminal:"
    Write-Output "  [Environment]::SetEnvironmentVariable('PATH', `"$binDir;`" + [Environment]::GetEnvironmentVariable('PATH', 'User'), 'User')"
  }
  Write-Output ''
  Write-Output 'Open Laneforge from the Start menu. Start Claude Code with Laneforge handoff: laneforge-cli claude'
}

function Get-Lanes {
  $worktrees = Join-Path $dataDir 'worktrees'
  if (-not (Test-Path $worktrees)) { return @() }
  @(Get-ChildItem -Directory $worktrees | ForEach-Object { Get-ChildItem -Directory $_.FullName } |
      Where-Object { Test-Path (Join-Path $_.FullName '.git') } | ForEach-Object { $_.FullName })
}

function Get-DirtyWorktrees {
  $ErrorActionPreference = 'Continue'
  foreach ($lane in Get-Lanes) {
    $status = & git -C $lane status --porcelain 2>$null
    if ($status) { $lane }
  }
}

function Remove-Data {
  $ErrorActionPreference = 'Continue'
  $repositories = @(foreach ($lane in Get-Lanes) {
      $common = & git -C $lane rev-parse --path-format=absolute --git-common-dir 2>$null
      if ($common) { $common }
    }) | Sort-Object -Unique

  Remove-Item -Recurse -Force $dataDir -ErrorAction Stop

  foreach ($common in $repositories) {
    if (Test-Path $common) { & git --git-dir=$common worktree prune 2>$null | Out-Null }
  }
  Write-Output "Deleted $dataDir. Your repositories and branches are unchanged."
}

function Uninstall-Laneforge([string]$DataMode) {
  if (Test-AppRunning) {
    Write-Failure 'Laneforge is running. Quit it (tray icon > Quit) and run .\install.ps1 -Uninstall again.'
    exit 1
  }

  $removed = $false
  if (Uninstall-App) {
    Write-Output "Removed $appDir"
    $removed = $true
  }
  Uninstall-ClaudePlugin
  Uninstall-CodexPlugin
  if (Test-Path $cli) {
    Remove-Item -Force $cli
    Write-Output "Removed $cli"
    $removed = $true
  }
  if (-not $removed) { Write-Output 'Laneforge was not installed.' }

  if (-not (Test-Path $dataDir)) { return }

  if ($DataMode -eq 'ask') {
    if (Test-Interactive) {
      Write-Output ''
      Write-Output "Delete your Laneforge data in $dataDir as well?"
      Write-Output "  database (repositories, agents, history), $((Get-Lanes).Count) agent worktree(s)"
      Write-Output '  Keep it to pick up where you left off after a reinstall.'
      $DataMode = if (Read-YesNo 'Delete data?') { 'delete' } else { 'keep' }
    }
    else {
      $DataMode = 'keep'
    }
  }

  if ($DataMode -eq 'keep') {
    Write-Output "Kept $dataDir. A reinstall picks it up again."
    return
  }

  $dirty = @(Get-DirtyWorktrees)
  if ($dirty.Count -gt 0) {
    Write-Output ''
    Write-Output 'These agent worktrees have uncommitted changes that would be lost:'
    $dirty | ForEach-Object { Write-Output "  $_" }
    Write-Output 'Committed work stays in your repositories on the lf/ branches.'
    if (Test-Interactive) {
      if (-not (Read-YesNo 'Delete them anyway?')) {
        Write-Output "Kept $dataDir."
        return
      }
    }
    else {
      Write-Failure "Kept $dataDir. Run .\install.ps1 -Uninstall in a terminal to confirm, or commit the changes first."
      exit 1
    }
  }

  Remove-Data
}

if ($Help) {
  Show-Usage
  exit 0
}

if ($KeepData -and $DeleteData) {
  Write-Failure '-KeepData and -DeleteData cannot be combined.'
  exit 2
}

if (-not $Uninstall -and ($KeepData -or $DeleteData)) {
  Write-Failure '-KeepData and -DeleteData only work with -Uninstall.'
  exit 2
}

if ($Uninstall) {
  $dataMode = if ($KeepData) { 'keep' } elseif ($DeleteData) { 'delete' } else { 'ask' }
  Uninstall-Laneforge $dataMode
}
else {
  Install-Laneforge
}
