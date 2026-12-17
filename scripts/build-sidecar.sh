#!/bin/sh
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
rid="${1:-${RID:-}}"

if [ -z "$rid" ]; then
  triple="$(rustc -vV | sed -n 's/^host: //p')"
  case "$triple" in
    aarch64-apple-darwin) rid="osx-arm64" ;;
    x86_64-apple-darwin) rid="osx-x64" ;;
    *) echo "Unsupported target $triple" >&2; exit 1 ;;
  esac
else
  case "$rid" in
    osx-arm64) triple="aarch64-apple-darwin" ;;
    osx-x64) triple="x86_64-apple-darwin" ;;
    *) echo "Unsupported runtime $rid" >&2; exit 1 ;;
  esac
fi

out="$root/artifacts/sidecar/$rid"
cd "$root/backend"
unset NoDefaultCurrentDirectoryInExePath
dotnet publish "$root/backend/src/Laneforge.Server/Laneforge.Server.csproj" -c Release -r "$rid" -o "$out"

binaries="$root/desktop/shell/binaries"
mkdir -p "$binaries"
cp "$out/Laneforge.Server" "$binaries/laneforge-host-$triple"
cp "$out/libe_sqlite3.dylib" "$binaries/libe_sqlite3.dylib"
echo "Sidecar ready: $binaries/laneforge-host-$triple"
