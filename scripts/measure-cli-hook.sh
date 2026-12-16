#!/bin/sh
set -eu

usage() {
  echo "Usage: measure-cli-hook.sh <laneforge-cli binary> <sidecar binary> --api old|new [--runs 50] [--label <text>] [--output <file>]" >&2
  exit 64
}

root="$(cd "$(dirname "$0")/.." && pwd)"
cli=""
sidecar=""
api=""
runs=50
label=""
output="$root/backend/benchmarks/results/cli-hook-start.md"
while [ $# -gt 0 ]; do
  case "$1" in
    --api|--runs|--label|--output)
      [ $# -ge 2 ] || usage
      case "$1" in
        --api) api="$2" ;;
        --runs) runs="$2" ;;
        --label) label="$2" ;;
        --output) output="$2" ;;
      esac
      shift 2
      ;;
    -*) usage ;;
    *) if [ -z "$cli" ]; then cli="$1"; elif [ -z "$sidecar" ]; then sidecar="$1"; else usage; fi; shift ;;
  esac
done
[ -x "$cli" ] && [ -x "$sidecar" ] || usage
cli="$(cd "$(dirname "$cli")" && pwd -P)/$(basename "$cli")"
sidecar="$(cd "$(dirname "$sidecar")" && pwd -P)/$(basename "$sidecar")"
mkdir -p "$(dirname "$output")"
output="$(cd "$(dirname "$output")" && pwd)/$(basename "$output")"
case "$api" in
  old) side=before; agent=claude; : "${label:=\`pre-69\`, \`laneforge-cli hook claude session-start\`}" ;;
  new) side=after; agent=claude-code; : "${label:=\`$(git -C "$root" branch --show-current)\`, \`laneforge-cli hook claude-code session-start\`}" ;;
  *) usage ;;
esac

work="$(cd "$(mktemp -d)" && pwd -P)"
user_home="$HOME"
host_pid=""

cleanup() {
  exec 3>&- 2>/dev/null || true
  if [ -n "$host_pid" ]; then
    kill "$host_pid" 2>/dev/null || true
    wait "$host_pid" 2>/dev/null || true
  fi
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM

mkdir -p "$work/home/.claude" "$work/home/.codex" "$work/data"
export HOME="$work/home" LANEFORGE_TOKEN="$(openssl rand -hex 32)" LANEFORGE_DATA_DIR="$work/data" LANEFORGE_HOOK_FILE="$work/data/hook.json"
export StoreOptions__DatabasePath="$work/data/laneforge.db" LaneOptions__WorktreeRoot="$work/data/worktrees"
printf '{"hook_event_name":"SessionStart","source":"startup","session_id":"00000000-0000-4000-8000-000000000069","cwd":"%s","transcript_path":"%s/none.jsonl"}' "$work" "$work" >"$work/input.json"

mkfifo "$work/stdin"
"$sidecar" <"$work/stdin" >"$work/out" 2>"$work/host.log" &
host_pid=$!
exec 3>"$work/stdin"
waited=0
until grep -q '^{"port":' "$work/out"; do
  kill -0 "$host_pid" 2>/dev/null && [ "$waited" -lt 600 ] || { tail -n 20 "$work/host.log" >&2; exit 1; }
  sleep 0.1
  waited=$((waited + 1))
done

echo "Hook command, $runs runs..."
perl -MTime::HiRes=time -e '
  my ($cli, $agent, $input, $runs) = @ARGV;
  for my $run (0 .. $runs) {
    open STDIN, "<", $input or die "input: $!";
    my $started = time;
    my $status = system { $cli } $cli, "hook", $agent, "session-start";
    my $elapsed = (time - $started) * 1000;
    die "hook failed with status $status\n" if $status != 0;
    printf STDERR "%.2f\n", $elapsed if $run > 0;
  }' "$cli" "$agent" "$work/input.json" "$runs" 2>"$work/times" >/dev/null || { tail -n 5 "$work/times" >&2; exit 1; }

percentile() {
  sort -n "$work/times" | awk -v share="$1" '
    { value[NR] = $1 }
    END {
      if (share == 50 && NR % 2 == 0) { printf "%.1f", (value[NR / 2] + value[NR / 2 + 1]) / 2; exit }
      rank = int(NR * share / 100); if (rank < NR * share / 100) rank++
      printf "%.1f", value[rank]
    }'
}

if [ "$(uname)" = Darwin ]; then
  machine="$(sysctl -n machdep.cpu.brand_string), macOS $(sw_vers -productVersion)"
else
  machine="$(uname -m), $(uname -sr)"
fi

{
  echo "title=Cli hook start"
  echo "code=$label"
  echo "entry=\`scripts/measure-cli-hook.sh --api $api\`"
  echo "machine=$machine, Native AOT, started on an idle machine."
  echo "input=wall time of one \`hook\` process from start to exit against a running sidecar, $runs runs after one warm-up run."
  echo "case=Hook command, median|$(percentile 50)|ms"
  echo "case=Hook command, p90|$(percentile 90)|ms"
} >"$work/measurement"
export HOME="$user_home"
sh "$root/scripts/benchmark.sh" script-report "$work/measurement" "$side" "$output"
