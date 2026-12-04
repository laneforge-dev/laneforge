$ErrorActionPreference = 'Stop'

$repoUrl = 'https://github.com/laneforge-dev/laneforge-design.git'
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root 'desktop\ui\src\design'
$versionFile = Join-Path $target 'VERSION'
$exitCode = 0

function Show-Usage {
  [Console]::Error.WriteLine('usage: scripts/sync-design.ps1 [--check | --quiet-check | --verify | <tag>]')
  exit 2
}

function New-TempDirectory {
  $path = Join-Path ([System.IO.Path]::GetTempPath()) ('laneforge-design-' + [guid]::NewGuid().ToString('N'))
  New-Item -ItemType Directory -Path $path | Out-Null
  $path
}

function Test-Reachable {
  $ErrorActionPreference = 'Continue'
  & git ls-remote --exit-code $repoUrl HEAD 2>&1 | Out-Null
  $LASTEXITCODE -eq 0
}

function Get-LatestTag {
  $ErrorActionPreference = 'Continue'
  $lines = & git ls-remote --tags --refs $repoUrl 'v*' 2>$null
  if ($LASTEXITCODE -ne 0) { return '' }
  $versions = foreach ($line in $lines) {
    if (($line -replace '.*refs/tags/', '') -match '^v([0-9]+)\.([0-9]+)\.([0-9]+)$') {
      [version]"$($Matches[1]).$($Matches[2]).$($Matches[3])"
    }
  }
  $latest = $versions | Sort-Object | Select-Object -Last 1
  if ($latest) { "v$latest" } else { '' }
}

function Get-CurrentTag {
  if (Test-Path $versionFile) { (Get-Content -Raw $versionFile) -replace '\s', '' } else { '' }
}

function Save-Snapshot([string]$tag, [string]$dest) {
  $work = New-TempDirectory
  try {
    $src = Join-Path $work 'src'
    & git -c core.autocrlf=false -c advice.detachedHead=false clone --quiet --depth 1 --branch $tag $repoUrl $src
    if ($LASTEXITCODE -ne 0) { throw "git clone of laneforge-design $tag failed" }
    if (Test-Path $dest) { Remove-Item -Recurse -Force $dest }
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
    Copy-Item -Recurse (Join-Path $src 'css'), (Join-Path $src 'fonts') $dest
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $dest 'css\index.css')
    foreach ($name in 'LICENSE', 'LICENSE.md', 'NOTICE') {
      $file = Join-Path $src $name
      if (Test-Path $file) { Copy-Item $file $dest }
    }
    [System.IO.File]::WriteAllText((Join-Path $dest 'VERSION'), "$tag`n")
  }
  finally {
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $work
  }
}

function Get-FileHashes([string]$dir) {
  $base = (Resolve-Path $dir).ProviderPath.TrimEnd('\')
  $hashes = @{}
  foreach ($file in Get-ChildItem -Recurse -File -Force $dir) {
    $hashes[$file.FullName.Substring($base.Length + 1)] = (Get-FileHash -Algorithm SHA256 $file.FullName).Hash
  }
  $hashes
}

function Compare-Trees([string]$left, [string]$right) {
  $leftHashes = Get-FileHashes $left
  $rightHashes = Get-FileHashes $right
  foreach ($path in (@($leftHashes.Keys) + @($rightHashes.Keys) | Sort-Object -Unique)) {
    if (-not $rightHashes.ContainsKey($path)) { "Only in ${left}: $path" }
    elseif (-not $leftHashes.ContainsKey($path)) { "Only in ${right}: $path" }
    elseif ($leftHashes[$path] -ne $rightHashes[$path]) { "Files $left\$path and $right\$path differ" }
  }
}

function Invoke-Check([bool]$quiet) {
  $latest = Get-LatestTag
  $current = Get-CurrentTag
  if (-not $latest) {
    if (-not $quiet) { Write-Output 'design sync check skipped: laneforge-design not reachable' }
    return
  }
  if ($current -eq $latest) {
    if (-not $quiet) { Write-Output "design up to date: $current" }
    return
  }
  $shown = if ($current) { $current } else { 'none' }
  Write-Output "design behind: $shown -> $latest. Run: rtk powershell -File scripts/sync-design.ps1 $latest"
  if (-not $quiet) { $script:exitCode = 1 }
}

function Invoke-Verify {
  if (-not (Test-Reachable)) {
    Write-Output 'design verify skipped: laneforge-design not reachable'
    return
  }
  $current = Get-CurrentTag
  if (-not $current) {
    Write-Output 'design verify failed: desktop/ui/src/design/VERSION is missing'
    $script:exitCode = 1
    return
  }
  $tmp = New-TempDirectory
  try {
    Save-Snapshot $current (Join-Path $tmp 'design')
    $differences = @(Compare-Trees (Join-Path $tmp 'design') $target)
    if ($differences.Count -eq 0) {
      Write-Output "design matches laneforge-design $current"
      return
    }
    Write-Output "design verify failed: desktop/ui/src/design differs from laneforge-design $current. Run: rtk powershell -File scripts/sync-design.ps1 $current"
    $differences | Select-Object -First 40
    $script:exitCode = 1
  }
  finally {
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $tmp
  }
}

function Invoke-Sync([string]$tag) {
  Save-Snapshot $tag $target
  $count = @(Get-ChildItem -Recurse -File -Force $target).Count
  Write-Output "synced laneforge-design ${tag}: $count files in desktop/ui/src/design"
}

$savedPrompt = $env:GIT_TERMINAL_PROMPT
$env:GIT_TERMINAL_PROMPT = '0'
try {
  $mode = if ($args.Count -gt 0) { [string]$args[0] } else { '' }
  switch -CaseSensitive ($mode) {
    '--check' { Invoke-Check $false; break }
    '--quiet-check' { Invoke-Check $true; break }
    '--verify' { Invoke-Verify; break }
    { $_ -eq '' -or $_.StartsWith('-') } { Show-Usage }
    default { Invoke-Sync $mode }
  }
}
finally {
  $env:GIT_TERMINAL_PROMPT = $savedPrompt
}

exit $exitCode
