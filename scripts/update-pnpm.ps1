$ErrorActionPreference = 'Continue'
$env:COREPACK_ENABLE_DOWNLOAD_PROMPT = '0'

Push-Location (Split-Path -Parent $PSScriptRoot)
try {
  & pnpm self-update latest *> $null
  $updated = $LASTEXITCODE -eq 0
  if (-not $updated -and (Get-Command corepack -ErrorAction SilentlyContinue)) {
    & corepack install --global pnpm@latest *> $null
    $updated = $LASTEXITCODE -eq 0
  }

  $version = & pnpm --version
  if ($updated) {
    Write-Output "Using pnpm $version."
  }
  else {
    Write-Output "Could not update pnpm. Continuing with pnpm $version."
  }
}
finally {
  Pop-Location
}
exit 0
