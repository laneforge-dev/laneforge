#!/bin/sh
event="${1:-}"
discovery="${LANEFORGE_HOOK_FILE:-$HOME/.laneforge/hook.json}"

case "$event" in
  session-start|stop|session-end) ;;
  *) exit 0 ;;
esac

input="$(cat)"
[ -r "$discovery" ] || exit 0
content="$(cat "$discovery" 2>/dev/null)" || exit 0
port="$(printf '%s' "$content" | sed -n 's/.*"port":\([0-9][0-9]*\).*/\1/p')"
token="$(printf '%s' "$content" | sed -n 's/.*"token":"\([A-Za-z0-9_-][A-Za-z0-9_-]*\)".*/\1/p')"
[ -n "$port" ] && [ -n "$token" ] || exit 0

umask 077
config="$(mktemp "${TMPDIR:-/tmp}/laneforge-codex-hook.XXXXXX")" || exit 0
trap 'rm -f "$config"' EXIT
printf 'header = "Authorization: Bearer %s"\n' "$token" > "$config"

timeout=5
[ "$event" = "session-end" ] && timeout=2
printf '%s' "$input" | curl --silent --fail --max-time "$timeout" \
  --config "$config" \
  --header "Content-Type: application/json" \
  --data-binary @- \
  "http://127.0.0.1:$port/api/hooks/codex/$event" 2>/dev/null || true
exit 0
