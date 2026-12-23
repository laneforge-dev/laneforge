param([string]$Rid)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$triples = [ordered]@{
  'win-x64'   = 'x86_64-pc-windows-msvc'
  'win-arm64' = 'aarch64-pc-windows-msvc'
}

if (-not $Rid) { $Rid = $env:RID }
if ($Rid) {
  if (-not $triples.Contains($Rid)) {
    [Console]::Error.WriteLine("Unsupported runtime $Rid")
    exit 1
  }
  $triple = $triples[$Rid]
}
else {
  $triple = (& rustc -vV | Where-Object { $_ -like 'host: *' }) -replace '^host: ', ''
  $Rid = $triples.Keys | Where-Object { $triples[$_] -eq $triple } | Select-Object -First 1
  if (-not $Rid) {
    [Console]::Error.WriteLine("Unsupported target $triple")
    exit 1
  }
}

$out = Join-Path $root "artifacts\sidecar\$Rid"
$savedSearchPath = $env:NoDefaultCurrentDirectoryInExePath
Push-Location (Join-Path $root 'backend')
try {
  Remove-Item Env:NoDefaultCurrentDirectoryInExePath -ErrorAction SilentlyContinue
  & dotnet publish (Join-Path $root 'backend\src\Laneforge.Server\Laneforge.Server.csproj') -c Release -r $Rid -o $out
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
  if ($null -ne $savedSearchPath) { $env:NoDefaultCurrentDirectoryInExePath = $savedSearchPath }
  Pop-Location
}

$binaries = Join-Path $root 'desktop\shell\binaries'
New-Item -ItemType Directory -Force -Path $binaries | Out-Null
$sidecar = Join-Path $binaries "laneforge-host-$triple.exe"
Copy-Item -Force (Join-Path $out 'Laneforge.Server.exe') $sidecar
Copy-Item -Force (Join-Path $out 'e_sqlite3.dll') (Join-Path $binaries 'e_sqlite3.dll')
Write-Output "Sidecar ready: $sidecar"
