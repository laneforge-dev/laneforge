#!/bin/sh
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
timeout_seconds=180
data_dir="$HOME/.laneforge-dev/data"
clear_data=0

for argument in "$@"; do
  case "$argument" in
    --clear) clear_data=1 ;;
    *)
      echo "Usage: $0 [--clear]" >&2
      exit 2
      ;;
  esac
done

if [ "$clear_data" -eq 1 ]; then
  echo "Clearing the development data in $data_dir..."
  rm -rf "$data_dir"
fi
sh "$root/scripts/update-pnpm.sh"
mkdir -p "$data_dir"

token="$(openssl rand -hex 32)"
workdir="$(mktemp -d)"
stdin_pipe="$workdir/stdin"
log="$workdir/host.log"
log_pipe="$workdir/log"
host_pid=""
tail_pid=""
mkfifo "$stdin_pipe" "$log_pipe"
touch "$log"

cleanup() {
  exec 3>&- 2>/dev/null || true
  if [ -n "$host_pid" ] && kill -0 "$host_pid" 2>/dev/null; then
    sleep 1
    kill "$host_pid" 2>/dev/null || true
  fi
  if [ -n "$tail_pid" ]; then
    kill "$tail_pid" 2>/dev/null || true
  fi
  rm -rf "$workdir"
}
trap cleanup EXIT
trap 'exit 130' INT TERM

triple="$(rustc -vV | sed -n 's/^host: //p')"
if [ ! -f "$root/desktop/shell/binaries/laneforge-host-$triple" ]; then
  echo "Sidecar binary missing (Tauri needs it to compile), building it once..."
  sh "$root/scripts/build-sidecar.sh"
fi

echo "Starting Laneforge server..."
cd "$root/backend"
LANEFORGE_DATA_DIR="$data_dir" LANEFORGE_TOKEN="$token" dotnet run --project "$root/backend/src/Laneforge.Server/Laneforge.Server.csproj" <"$stdin_pipe" >"$log" 2>&1 &
host_pid=$!
exec 3>"$stdin_pipe"

sed 's/^/[host] /' <"$log_pipe" &
tail -n +1 -f "$log" >"$log_pipe" &
tail_pid=$!

port=""
elapsed=0
while [ -z "$port" ]; do
  if ! kill -0 "$host_pid" 2>/dev/null; then
    echo "Laneforge server exited before it was ready." >&2
    exit 1
  fi
  if [ "$elapsed" -ge "$timeout_seconds" ]; then
    echo "Laneforge server was not ready after ${timeout_seconds}s." >&2
    exit 1
  fi
  port="$(sed -n 's/^{"port":\([0-9][0-9]*\)}.*$/\1/p' "$log" | head -n 1)"
  if [ -z "$port" ]; then
    sleep 1
    elapsed=$((elapsed + 1))
  fi
done

echo "Laneforge server ready on 127.0.0.1:$port, starting the Tauri app..."
cd "$root/desktop/ui"
LANEFORGE_DEV_HOST_PORT="$port" LANEFORGE_TOKEN="$token" pnpm tauri dev
