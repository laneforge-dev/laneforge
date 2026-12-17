#!/bin/sh
set -eu

usage() {
  echo "Usage: measure-radar-build.sh <sidecar binary> [--builds 3] [--label <text>] [--output <file>]" >&2
  exit 64
}

root="$(cd "$(dirname "$0")/.." && pwd)"
binary=""
builds=3
label=""
output="$root/backend/benchmarks/results/audit-11-radar-watcher-build.md"
while [ $# -gt 0 ]; do
  case "$1" in
    --builds|--label|--output)
      [ $# -ge 2 ] || usage
      case "$1" in
        --builds) builds="$2" ;;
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
: "${label:=\`$(git -C "$root" branch --show-current)\`, \`Laneforge.Server\`}"

work="$(cd "$(mktemp -d)" && pwd -P)"
user_home="$HOME"
token="$(openssl rand -hex 32)"
host_pid=""

cleanup() {
  { exec 3>&-; } 2>/dev/null || true
  if [ -n "$host_pid" ]; then kill "$host_pid" 2>/dev/null || true; wait "$host_pid" 2>/dev/null || true; fi
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM

mkdir -p "$work/home/.claude/projects" "$work/home/.codex/sessions" "$work/repo" "$work/data"
dotnet new console -o "$work/repo/app" -n BuildProbe >/dev/null
printf 'bin/\nobj/\n' >"$work/repo/.gitignore"
git -C "$work/repo" init -q -b main
git -C "$work/repo" add -A
git -C "$work/repo" -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q -m Initial

export DOTNET_CLI_HOME="$user_home"
export HOME="$work/home" LANEFORGE_TOKEN="$token" LANEFORGE_DATA_DIR="$work/data" LANEFORGE_HOOK_FILE="$work/data/hook.json"
export StoreOptions__DatabasePath="$work/data/laneforge.db" LaneOptions__WorktreeRoot="$work/data/worktrees"

mkfifo "$work/stdin"
"$binary" <"$work/stdin" >"$work/out" 2>"$work/err" &
host_pid=$!
exec 3>"$work/stdin"
port=""
waited=0
while [ -z "$port" ]; do
  kill -0 "$host_pid" 2>/dev/null && [ "$waited" -lt 600 ] || { tail -n 20 "$work/err" >&2; exit 1; }
  port="$(sed -n 's/^{"port":\([0-9][0-9]*\)}.*$/\1/p' "$work/out" | head -n 1)"
  [ -n "$port" ] || { sleep 0.1; waited=$((waited + 1)); }
done

request() {
  curl -fsS -X "$1" -H "Authorization: Bearer $token" -H "Content-Type: application/json" ${3:+--data "$3"} "http://127.0.0.1:$port$2"
}

json() {
  perl -MJSON::PP -e 'my $data = decode_json(join "", <STDIN>); print eval $ARGV[0]' "$1"
}

metrics() {
  request GET /api/diagnostics/metrics | perl -MJSON::PP -e '
    my $data = decode_json(join "", <STDIN>);
    my %total = (kept => 0, ignored => 0, refreshes => 0);
    for my $metric (@{ ref $data eq "ARRAY" ? $data : $data->{metrics} }) {
      $total{$metric->{tags}{outcome}} += $metric->{count} if $metric->{name} eq "app.radar.watcher.events";
      $total{refreshes} += $metric->{count} if $metric->{name} eq "app.radar.refresh.duration";
    }
    print "$total{kept} $total{ignored} $total{refreshes}\n";'
}

repository_id="$(request POST /api/repos "{\"path\":\"$work/repo\"}" | json '$data->{id}')"
lane="$(request POST "/api/repos/$repository_id/lanes" '{"name":"build"}')"
worktree="$(printf '%s' "$lane" | json '$data->{worktreePath}')"
[ -d "$worktree/app" ] || { echo "The lane has no worktree: $lane" >&2; exit 1; }
sleep 2

: >"$work/counts"
run=1
while [ "$run" -le "$builds" ]; do
  rm -rf "$worktree/app/bin" "$worktree/app/obj"
  sleep 1
  set -- $(metrics)
  kept_before=$1 ignored_before=$2 refreshes_before=$3
  (cd "$worktree/app" && HOME="$user_home" dotnet build -nologo -v q >/dev/null)
  sleep 2
  set -- $(metrics)
  echo "$(($1 - kept_before)) $(($2 - ignored_before)) $(($3 - refreshes_before))" >>"$work/counts"
  run=$((run + 1))
done
median() { awk -v column="$1" '{ print $column }' "$work/counts" | sort -n | awk '{ value[NR] = $1 } END { print NR % 2 ? value[(NR + 1) / 2] : int((value[NR / 2] + value[NR / 2 + 1]) / 2) }'; }

if [ "$(uname)" = Darwin ]; then
  machine="$(sysctl -n machdep.cpu.brand_string), macOS $(sw_vers -productVersion)"
else
  machine="$(uname -m), $(uname -sr)"
fi

{
  echo "title=Radar watcher events during a build"
  echo "code=$label"
  echo "entry=\`scripts/measure-radar-build.sh\`"
  echo "machine=$machine, Native AOT, started on an idle machine."
  echo "input=one registered repository with a \`dotnet new console\` project and one lane; $builds clean \`dotnet build\` runs inside the lane worktree; file events counted by \`app.radar.watcher.events\` and radar refreshes by \`app.radar.refresh.duration\` (GET /api/diagnostics/metrics) per build, median."
  echo "case=Watcher events per build, kept|$(median 1)|events"
  echo "case=Watcher events per build, ignored|$(median 2)|events"
  echo "case=Radar refreshes per build|$(median 3)|refreshes"
} >"$work/measurement"
export HOME="$user_home"
sh "$root/scripts/benchmark.sh" script-report "$work/measurement" after "$output"
