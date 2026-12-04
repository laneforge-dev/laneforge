#!/bin/sh
event="${1:-}"
discovery="${LANEFORGE_HOOK_FILE:-$HOME/.laneforge/hook.json}"
wait_seconds="${LANEFORGE_HOOK_WAIT_SECONDS:-3300}"

case "$event" in
  session-start|stop|wait|session-end|pending-input) ;;
  *) exit 0 ;;
esac

input="$(cat)"
if [ "$event" = "session-start" ] && [ -n "${LANEFORGE_CLAUDE_SESSION_FILE:-}" ]; then
  (umask 077 && printf '%s' "$input" > "$LANEFORGE_CLAUDE_SESSION_FILE") 2>/dev/null
fi

read_discovery() {
  [ -r "$discovery" ] || return 1
  content="$(cat "$discovery" 2>/dev/null)" || return 1
  port="$(printf '%s' "$content" | sed -n 's/.*"port":\([0-9][0-9]*\).*/\1/p')"
  token="$(printf '%s' "$content" | sed -n 's/.*"token":"\([A-Za-z0-9_-][A-Za-z0-9_-]*\)".*/\1/p')"
  [ -n "$port" ] && [ -n "$token" ]
}

post() {
  printf 'header = "Authorization: Bearer %s"\n' "$token" > "$config"
  printf '%s' "$input" | curl --silent --fail --max-time "$1" \
    --config "$config" \
    --header "Content-Type: application/json" \
    --data-binary @- \
    "http://127.0.0.1:$port/api/hooks/claude-code/$event"
}

umask 077
config="$(mktemp "${TMPDIR:-/tmp}/laneforge-hook.XXXXXX")" || exit 0
trap 'rm -f "$config"' EXIT

if [ "$event" != "wait" ]; then
  read_discovery || exit 0
  timeout=5
  if [ "$event" = "pending-input" ]; then
    timeout=575
    if [ "${2:-}" = "quick" ]; then
      timeout=4
    fi
  fi
  post "$timeout" 2>/dev/null
  exit 0
fi

started="$(date +%s)"
while [ $(( $(date +%s) - started )) -lt "$wait_seconds" ]; do
  if ! read_discovery; then
    sleep 10
    continue
  fi
  message="$(post 70 2>/dev/null)"
  status=$?
  if [ "$status" -eq 0 ] && [ -n "$message" ]; then
    printf '%s\n' "$message" >&2
    exit 2
  fi
  if [ "$status" -eq 22 ]; then
    exit 0
  fi
  if [ "$status" -ne 0 ]; then
    sleep 10
  fi
done
exit 0
