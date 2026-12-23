#!/bin/sh
set -eu

usage() {
  echo "Usage: measure-sidecar.sh <sidecar binary> --api old|new [--runs 10] [--idle-seconds 60] [--label <text>] [--output <file>]" >&2
  exit 64
}

root="$(cd "$(dirname "$0")/.." && pwd)"
binary=""
api=""
runs=10
idle_seconds=60
label=""
output="$root/backend/benchmarks/results/sidecar-startup-memory.md"
while [ $# -gt 0 ]; do
  case "$1" in
    --api|--runs|--idle-seconds|--label|--output)
      [ $# -ge 2 ] || usage
      case "$1" in
        --api) api="$2" ;;
        --runs) runs="$2" ;;
        --idle-seconds) idle_seconds="$2" ;;
        --label) label="$2" ;;
        --output) output="$2" ;;
      esac
      shift 2
      ;;
    -*) usage ;;
    *) [ -z "$binary" ] || usage; binary="$1"; shift ;;
  esac
done
[ -x "$binary" ] || usage
mkdir -p "$(dirname "$output")"
output="$(cd "$(dirname "$output")" && pwd)/$(basename "$output")"
binary="$(cd "$(dirname "$binary")" && pwd -P)/$(basename "$binary")"
case "$api" in
  old) side=before; agent_key='"vendor":"claudeCode"'; : "${label:=\`pre-69\`, \`Laneforge.Host\`}" ;;
  new) side=after; agent_key='"agentId":"claude-code"'; : "${label:=\`$(git -C "$root" branch --show-current)\`, \`Laneforge.Server\`}" ;;
  *) usage ;;
esac

fixture="$root/backend/benchmarks/fixtures/observed/claude-20mb.jsonl"
[ -f "$fixture" ] || sh "$root/scripts/benchmark.sh" fixtures

work="$(cd "$(mktemp -d)" && pwd -P)"
user_home="$HOME"
token="$(openssl rand -hex 32)"
host_pid=""

stop_host() {
  exec 3>&- 2>/dev/null || true
  if [ -n "$host_pid" ]; then
    wait "$host_pid" 2>/dev/null || true
    host_pid=""
  fi
}

cleanup() {
  if [ -n "$host_pid" ]; then kill "$host_pid" 2>/dev/null || true; fi
  stop_host
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM

mkdir -p "$work/home/.claude/projects/-repo" "$work/home/.codex/sessions" "$work/repo"
git -C "$work/repo" init -q -b main
git -C "$work/repo" -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q --allow-empty -m Initial
session="00000000-0000-4000-8000-000000000069"
sed -e "s|\"cwd\":\"/repo\"|\"cwd\":\"$work/repo\"|g" -e "s|\"sessionId\":\"s\"|\"sessionId\":\"$session\"|g" "$fixture" >"$work/home/.claude/projects/-repo/$session.jsonl"

use_data() {
  mkdir -p "$1"
  export HOME="$work/home" LANEFORGE_TOKEN="$token" LANEFORGE_DATA_DIR="$1" LANEFORGE_HOOK_FILE="$1/hook.json"
  export StoreOptions__DatabasePath="$1/laneforge.db" LaneOptions__WorktreeRoot="$1/worktrees"
}

start_to_port() {
  perl -MTime::HiRes=time -MIPC::Open2 -e '
    my $started = time;
    my $pid = open2(my $out, my $in, $ARGV[0]);
    while (my $line = <$out>) {
      next unless $line =~ /^\{"port":\d+\}/;
      printf "%.1f\n", (time - $started) * 1000;
      close $in;
      while (<$out>) {}
      waitpid $pid, 0;
      exit 0;
    }
    exit 1;' "$binary" 2>>"$work/host.log" || { tail -n 20 "$work/host.log" >&2; exit 1; }
}

percentile() {
  sort -n "$1" | awk -v share="$2" '
    { value[NR] = $1 }
    END {
      if (share == 50 && NR % 2 == 0) { printf "%.0f", (value[NR / 2] + value[NR / 2 + 1]) / 2; exit }
      rank = int(NR * share / 100); if (rank < NR * share / 100) rank++
      printf "%.0f", value[rank]
    }'
}

rss_mb() { ps -o rss= -p "$host_pid" | awk '{ printf "%.1f", $1 / 1024 }'; }

post() {
  curl -fsS -X POST -H "Authorization: Bearer $token" -H "Content-Type: application/json" --data "$2" "http://127.0.0.1:$port$1"
}

echo "Start to port, fresh data, $runs runs..."
: >"$work/fresh"
run=1
while [ "$run" -le "$runs" ]; do
  use_data "$work/fresh-$run"
  start_to_port >>"$work/fresh"
  run=$((run + 1))
done

echo "Memory, $idle_seconds s idle, then one 20 MB import..."
use_data "$work/populated"
mkfifo "$work/stdin"
"$binary" <"$work/stdin" >"$work/out" 2>>"$work/host.log" &
host_pid=$!
exec 3>"$work/stdin"
port=""
waited=0
while [ -z "$port" ]; do
  kill -0 "$host_pid" 2>/dev/null && [ "$waited" -lt 600 ] || { tail -n 20 "$work/host.log" >&2; exit 1; }
  port="$(sed -n 's/^{"port":\([0-9][0-9]*\)}.*$/\1/p' "$work/out" | head -n 1)"
  [ -n "$port" ] || { sleep 0.1; waited=$((waited + 1)); }
done
sleep "$idle_seconds"
idle_rss="$(rss_mb)"
post /api/repos "{\"path\":\"$work/repo\"}" >/dev/null
imported="$(post /api/session-imports "{\"sessions\":[{$agent_key,\"externalSessionId\":\"$session\"}]}")"
case "$imported" in
  *'"skipped":[]'*) ;;
  *) echo "The import was skipped: $imported" >&2; exit 1 ;;
esac
import_rss="$(rss_mb)"
stop_host

echo "Start to port, populated database, $runs runs..."
: >"$work/populated-times"
run=1
while [ "$run" -le "$runs" ]; do
  start_to_port >>"$work/populated-times"
  run=$((run + 1))
done

if [ "$(uname)" = Darwin ]; then
  machine="$(sysctl -n machdep.cpu.brand_string), macOS $(sw_vers -productVersion)"
else
  machine="$(uname -m), $(uname -sr)"
fi

{
  echo "title=Sidecar startup and memory"
  echo "code=$label"
  echo "entry=\`scripts/measure-sidecar.sh --api $api\`"
  echo "machine=$machine, Native AOT, started on an idle machine."
  echo "input=$runs starts per case; resident set size (RSS) $idle_seconds s after ready without a UI, and right after importing \`observed/claude-20mb.jsonl\` through the import route."
  echo "case=Start to port, fresh data, median|$(percentile "$work/fresh" 50)|ms"
  echo "case=Start to port, fresh data, p90|$(percentile "$work/fresh" 90)|ms"
  echo "case=Start to port, populated database, median|$(percentile "$work/populated-times" 50)|ms"
  echo "case=Start to port, populated database, p90|$(percentile "$work/populated-times" 90)|ms"
  echo "case=RSS idle|$idle_rss|MB"
  echo "case=RSS after a 20 MB import|$import_rss|MB"
} >"$work/measurement"
export HOME="$user_home"
sh "$root/scripts/benchmark.sh" script-report "$work/measurement" "$side" "$output"
