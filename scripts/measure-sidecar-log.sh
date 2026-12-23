#!/bin/sh
set -eu

usage() {
  echo "Usage: measure-sidecar-log.sh <sidecar binary> --api old|new [--seconds 600] [--label <text>] [--output <file>]" >&2
  exit 64
}

root="$(cd "$(dirname "$0")/.." && pwd)"
binary=""
api=""
seconds=600
label=""
output="$root/backend/benchmarks/results/sidecar-log-volume.md"
while [ $# -gt 0 ]; do
  case "$1" in
    --api|--seconds|--label|--output)
      [ $# -ge 2 ] || usage
      case "$1" in
        --api) api="$2" ;;
        --seconds) seconds="$2" ;;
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

work="$(cd "$(mktemp -d)" && pwd -P)"
user_home="$HOME"
token="$(openssl rand -hex 32)"
host_pid=""

cleanup() {
  if [ -n "$host_pid" ]; then kill "$host_pid" 2>/dev/null || true; wait "$host_pid" 2>/dev/null || true; fi
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT TERM

mkdir -p "$work/home/.claude/projects" "$work/home/.codex/sessions" "$work/repo" "$work/bin" "$work/data"
cp "$root/desktop/ui/e2e-real/fixtures/bin/claude" "$work/bin/fake-claude"
{
  echo '#!/bin/sh'
  echo 'if [ "$1" = "auth" ] && [ "$2" = "status" ]; then'
  echo "  printf '%s\\n' '{\"loggedIn\":true,\"authMethod\":\"claude.ai\"}'"
  echo '  exit 0'
  echo 'fi'
  echo "exec \"$work/bin/fake-claude\" \"\$@\""
} >"$work/bin/claude"
chmod +x "$work/bin/claude" "$work/bin/fake-claude"
git -C "$work/repo" init -q -b main
git -C "$work/repo" -c user.name=Bench -c user.email=bench@laneforge.invalid commit -q --allow-empty -m Initial

export HOME="$work/home" PATH="$work/bin:$PATH" LANEFORGE_TOKEN="$token" LANEFORGE_DATA_DIR="$work/data" LANEFORGE_HOOK_FILE="$work/data/hook.json"
export StoreOptions__DatabasePath="$work/data/laneforge.db" LaneOptions__WorktreeRoot="$work/data/worktrees"
export ClaudeCodeOptions__ExecutablePath="$work/bin/claude" ObservedSessionsOptions__ClaudeHomePath="$work/home/.claude" ObservedSessionsOptions__CodexHomePath="$work/home/.codex"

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

send() {
  curl -sS -X POST -H "Authorization: Bearer $token" -H "Content-Type: application/json" --data "$2" "http://127.0.0.1:$port$1"
}

post() {
  curl -fsS -X POST -H "Authorization: Bearer $token" -H "Content-Type: application/json" --data "$2" "http://127.0.0.1:$port$1"
}

repository=""
attempts=0
while [ -z "$repository" ]; do
  repository="$(post /api/repos "{\"path\":\"$work/repo\"}" 2>/dev/null)" || repository=""
  attempts=$((attempts + 1))
  [ -n "$repository" ] || { [ "$attempts" -lt 300 ] || { tail -n 20 "$work/err" >&2; exit 1; }; sleep 0.1; }
done
case "$api" in
  old)
    repository_id="$(printf '%s' "$repository" | sed -n 's/.*"id":"\([0-9a-f-]*\)".*/\1/p')"
    started="$(send /api/agents "{\"vendor\":\"claudeCode\",\"repositoryId\":\"$repository_id\",\"laneName\":\"log-volume\",\"prompt\":\"Summarize the repository.\"}")"
    ;;
  new)
    repository_id="$(printf '%s' "$repository" | sed -n 's/^{"id":"\([0-9a-f-]*\)".*/\1/p')"
    lane="$(post "/api/repos/$repository_id/lanes" '{"name":"log-volume"}')"
    lane_id="$(printf '%s' "$lane" | sed -n 's/^{"id":"\([0-9a-f-]*\)".*/\1/p')"
    started="$(send /api/agents "{\"agentId\":\"claude-code\",\"laneId\":\"$lane_id\",\"prompt\":\"Summarize the repository.\"}")"
    ;;
esac
case "$started" in
  *'"id":"'*) ;;
  *) echo "The session did not start: $started" >&2; exit 1 ;;
esac

sleep "$seconds"
lines="$(wc -l <"$work/err" | tr -d ' ')"
exec 3>&-

if [ "$(uname)" = Darwin ]; then
  machine="$(sysctl -n machdep.cpu.brand_string), macOS $(sw_vers -productVersion)"
else
  machine="$(uname -m), $(uname -sr)"
fi
minutes=$((seconds / 60))

{
  echo "title=Sidecar log volume"
  echo "code=$label"
  echo "entry=\`scripts/measure-sidecar-log.sh --api $api\`"
  echo "machine=$machine, Native AOT, default logging configuration."
  echo "input=one repository and one managed Claude Code session (the deterministic fake \`desktop/ui/e2e-real/fixtures/bin/claude\`) started through the API; stderr lines counted for $minutes min after the start."
  echo "case=Sidecar stderr lines per 10 min, one running agent|$((lines * 600 / seconds))|lines"
} >"$work/measurement"
export HOME="$user_home"
sh "$root/scripts/benchmark.sh" script-report "$work/measurement" "$side" "$output"
