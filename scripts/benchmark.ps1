$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

Push-Location (Join-Path $root 'backend')
try {
  & dotnet run --project (Join-Path $root 'backend\tools\Laneforge.BenchmarkReport\Laneforge.BenchmarkReport.csproj') -- @args
  exit $LASTEXITCODE
}
finally {
  Pop-Location
}
