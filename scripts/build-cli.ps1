param([string]$Rid)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
if (-not $Rid) { $Rid = $env:RID }
if (-not $Rid) {
  if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { $Rid = 'win-arm64' } else { $Rid = 'win-x64' }
}
$output = Join-Path $root "artifacts\cli\$Rid"

$savedSearchPath = $env:NoDefaultCurrentDirectoryInExePath
Push-Location (Join-Path $root 'backend')
try {
  Remove-Item Env:NoDefaultCurrentDirectoryInExePath -ErrorAction SilentlyContinue
  & dotnet publish (Join-Path $root 'backend\src\Laneforge.Cli\Laneforge.Cli.csproj') `
    --configuration Release `
    --runtime $Rid `
    --self-contained true `
    --output $output
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
  if ($null -ne $savedSearchPath) { $env:NoDefaultCurrentDirectoryInExePath = $savedSearchPath }
  Pop-Location
}

if ($Rid -like 'win-*') { Join-Path $output 'laneforge-cli.exe' } else { Join-Path $output 'laneforge-cli' }
