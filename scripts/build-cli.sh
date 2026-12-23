#!/bin/sh
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
rid="${1:-${RID:-osx-arm64}}"
output="$root/artifacts/cli/$rid"

cd "$root/backend"
unset NoDefaultCurrentDirectoryInExePath
dotnet publish "$root/backend/src/Laneforge.Cli/Laneforge.Cli.csproj" \
  --configuration Release \
  --runtime "$rid" \
  --self-contained true \
  --output "$output"

echo "$output/laneforge-cli"
