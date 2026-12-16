#!/bin/sh
set -eu

usage() {
  echo "Usage: measure-sidecar-observed.sh <sidecar binary> --api old|new [--days 7] [--per-day 20] [--settle-seconds 60] [--idle-seconds 300] [--runs 5] [--label <text>] [--output <file>]" >&2
  exit 64
}

root="$(cd "$(dirname "$0")/.." && pwd)"
binary=""
api=""
days=7
per_day=20
settle_seconds=60
idle_seconds=300
after_restart_seconds=30
runs=5
label=""
output="$root/backend/benchmarks/results/audit-2-15-observed-discovery.md"
while [ $# -gt 0 ]; do
  case "$1" in
    --api|--days|--per-day|--settle-seconds|--idle-seconds|--runs|--label|--output)
      [ $# -ge 2 ] || usage
      case "$1" in
        --api) api="$2" ;;
        --days) days="$2" ;;
        --per-day) per_day="$2" ;;
        --settle-seconds) settle_seconds="$2" ;;
        --idle-seconds) idle_seconds="$2" ;;
        --runs) runs="$2" ;;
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
  old) side=before; : "${label:=\`pre-69\`, \`Laneforge.Host\`}" ;;
  new) side=after; : "${label:=\`$(git -C "$root" branch --show-current)\`, \`Laneforge.Server\`}" ;;
  *) usage ;;
esac

fixture="$root/backend/benchmarks/fixtures/observed/claude-20mb.jsonl"
[ -f "$fixture" ] || sh "$root/scripts/benchmark.sh" fixtures

work="$(cd "$(mktemp -d)" && pwd -P)"
user_home="$HOME"
token="$(openssl rand -hex 32)"
host_pid=""
port=""

stop_host() {
  { exec 3>&-; } 2>/dev/null || true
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

projects="$work/home/.claude/projects/-repo"
mkdir -p "$projects" "$work/home/.codex/sessions" "$work/repo" "$work/data"
git -C "$work/repo" init -q -b main
git -C "$work/repo" -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q --allow-empty -m Initial

lines="$(wc -l <"$fixture" | tr -d ' ')"
files=$((days * per_day))
slice=$((lines / files))
day=0
while [ "$day" -lt "$days" ]; do
  stamp="$(date -v-"${day}"d +%Y%m%d1200)"
  index=0
  while [ "$index" -lt "$per_day" ]; do
    number=$((day * per_day + index))
    session="$(printf '00000000-0000-4000-8000-%012d' "$number")"
    first=$((number * slice + 1))
    last=$((first + slice - 1))
    sed -n "${first},${last}p" "$fixture" \
      | sed -e "s|\"cwd\":\"/repo\"|\"cwd\":\"$work/repo\"|g" -e "s|\"sessionId\":\"s\"|\"sessionId\":\"$session\"|g" >"$projects/$session.jsonl"
    touch -t "$stamp" "$projects/$session.jsonl"
    index=$((index + 1))
  done
  day=$((day + 1))
done
bytes="$(du -sk "$projects" | awk '{ printf "%.1f", $1 / 1024 }')"

export HOME="$work/home" LANEFORGE_TOKEN="$token" LANEFORGE_DATA_DIR="$work/data" LANEFORGE_HOOK_FILE="$work/data/hook.json"
export StoreOptions__DatabasePath="$work/data/laneforge.db" LaneOptions__WorktreeRoot="$work/data/worktrees"

start_host() {
  rm -f "$work/stdin" "$work/out"
  mkfifo "$work/stdin"
  started="$(perl -MTime::HiRes=time -e 'printf "%.6f", time')"
  "$binary" <"$work/stdin" >"$work/out" 2>>"$work/host.log" &
  host_pid=$!
  exec 3>"$work/stdin"
  port=""
  waited=0
  while [ -z "$port" ]; do
    kill -0 "$host_pid" 2>/dev/null && [ "$waited" -lt 6000 ] || { tail -n 20 "$work/host.log" >&2; exit 1; }
    port="$(sed -n 's/^{"port":\([0-9][0-9]*\)}.*$/\1/p' "$work/out" | head -n 1)"
    [ -n "$port" ] || { perl -e 'select undef, undef, undef, 0.002'; waited=$((waited + 1)); }
  done
  perl -MTime::HiRes=time -e 'printf "%.1f\n", (time - $ARGV[0]) * 1000' "$started"
}

cpu_seconds() {
  ps -o time= -p "$host_pid" | awk '{ n = split($1, part, ":"); seconds = 0; for (i = 1; i <= n; i++) seconds = seconds * 60 + part[i]; printf "%.2f", seconds }'
}

request() {
  curl -fsS -X "$1" -H "Authorization: Bearer $token" -H "Content-Type: application/json" ${3:+--data "$3"} "http://127.0.0.1:$port$2"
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

echo "First start: register the repository, turn discovery on, settle $settle_seconds s..."
start_host >/dev/null
request POST /api/repos "{\"path\":\"$work/repo\"}" >/dev/null
mode="$(request GET /api/settings | perl -MJSON::PP -e 'print decode_json(join "", <STDIN>)->{defaultMode}')"
request PUT /api/settings "{\"defaultMode\":\"$mode\",\"discoverSessions\":true}" >/dev/null
sleep "$settle_seconds"

echo "Idle CPU with discovery on, $idle_seconds s..."
before="$(cpu_seconds)"
sleep "$idle_seconds"
after="$(cpu_seconds)"
idle_cpu="$(awk -v a="$after" -v b="$before" -v s="$idle_seconds" 'BEGIN { printf "%.2f", (a - b) / s * 100 }')"
stop_host

echo "Restart with $days days of files, $runs runs..."
: >"$work/restart-times"
: >"$work/restart-cpu"
run=1
while [ "$run" -le "$runs" ]; do
  start_host >>"$work/restart-times"
  sleep "$after_restart_seconds"
  cpu_seconds >>"$work/restart-cpu"
  echo >>"$work/restart-cpu"
  stop_host
  run=$((run + 1))
done
restart_cpu="$(sort -n "$work/restart-cpu" | awk 'NF { value[++n] = $1 } END { printf "%.2f", n % 2 ? value[(n + 1) / 2] : (value[n / 2] + value[n / 2 + 1]) / 2 }')"

if [ "$(uname)" = Darwin ]; then
  machine="$(sysctl -n machdep.cpu.brand_string), macOS $(sw_vers -productVersion)"
else
  machine="$(uname -m), $(uname -sr)"
fi

{
  echo "title=Observed discovery idle and restart"
  echo "code=$label"
  echo "entry=\`scripts/measure-sidecar-observed.sh --api $api\`"
  echo "machine=$machine, Native AOT, started on an idle machine."
  echo "input=$files Claude Code transcripts ($bytes MB, slices of \`observed/claude-20mb.jsonl\`) spread over the last $days days in one project of a registered repository; discovery on, settled for $settle_seconds s; idle CPU over $idle_seconds s as a share of one core; $runs restarts on the same data, CPU time used in the first $after_restart_seconds s after each start."
  echo "case=Idle CPU with discovery on|$idle_cpu|%"
  echo "case=Restart with $days days of files, start to port, median|$(percentile "$work/restart-times" 50)|ms"
  echo "case=Restart with $days days of files, CPU in the first $after_restart_seconds s, median|$restart_cpu|s"
} >"$work/measurement"
export HOME="$user_home"
sh "$root/scripts/benchmark.sh" script-report "$work/measurement" "$side" "$output"
