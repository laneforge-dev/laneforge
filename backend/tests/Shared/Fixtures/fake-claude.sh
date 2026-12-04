#!/bin/sh
if [ "$1" = "--version" ]; then
  echo "2.0.45 (Claude Code)"
  exit 0
fi
if [ "$1" = "agents" ] && [ "$2" = "--json" ]; then
  printf '[]\n'
  exit 0
fi
session="fake-session-$$"
mode=""
while [ $# -gt 0 ]; do
  case "$1" in
    --resume) session="$2"; shift 2 ;;
    --permission-mode) mode="$2"; shift 2 ;;
    *) shift ;;
  esac
done
for name in $(env | cut -d= -f1); do
  case "$name" in
    CLAUDE*|*CLAUDE_CODE*) echo "leaked $name" >&2; exit 9 ;;
  esac
done
echo "fake claude started" >&2
reply() {
  echo '{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"'"$1"'"}]},"session_id":"'"$session"'"}'
  echo '{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.0'"$turn"',"usage":{"input_tokens":10,"output_tokens":5},"result":"'"$1"'","session_id":"'"$session"'"}'
}
field() {
  printf '%s' "$2" | sed -n 's/.*"'"$1"'":"\([^"]*\)".*/\1/p'
}
echo '{"type":"system","subtype":"hook_started","hook_id":"h1","session_id":"'"$session"'"}'
turn=0
while IFS= read -r line; do
  case "$line" in
    *control_request*)
      echo '{"type":"control_response","response":{"subtype":"success","request_id":"r"}}'
      continue
      ;;
  esac
  turn=$((turn + 1))
  prompt=$(printf '%s' "$line" | sed -n 's/.*"content":"\([^"]*\)".*/\1/p')
  echo '{"type":"system","subtype":"init","cwd":"'"$(pwd)"'","session_id":"'"$session"'","model":"fake","permissionMode":"'"$mode"'"}'
  case "$prompt" in
    SLOW*)
      echo '{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"working"}]},"session_id":"'"$session"'"}'
      IFS= read -r control
      echo '{"type":"control_response","response":{"subtype":"success","request_id":"r"}}'
      echo '{"type":"result","subtype":"error_during_execution","is_error":true,"total_cost_usd":0.0'"$turn"',"usage":{"input_tokens":10,"output_tokens":5},"session_id":"'"$session"'"}'
      continue
      ;;
    MODE*)
      prompt="$prompt $mode"
      ;;
    REPLAY:*)
      cat "$(dirname "$0")/ClaudeCode/${prompt#REPLAY:}"
      continue
      ;;
    ASK:*)
      command="${prompt#ASK:}"
      echo '{"type":"control_request","request_id":"perm_'"$turn"'","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"'"$command"'","description":"Run it"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"'"$command"'"}],"behavior":"allow","destination":"localSettings"}],"tool_use_id":"toolu_'"$turn"'"}}'
      IFS= read -r answer
      case "$answer" in
        *'"destination":"session"'*) reply "allowed for session: $command" ;;
        *'"behavior":"allow"'*) reply "allowed: $command" ;;
        *) reply "denied: $(field message "$answer")" ;;
      esac
      continue
      ;;
    QUESTION*)
      echo '{"type":"control_request","request_id":"perm_'"$turn"'","request":{"subtype":"can_use_tool","tool_name":"AskUserQuestion","input":{"questions":[{"question":"Which color?","header":"Color","multiSelect":false,"options":[{"label":"Red","description":"Warm"},{"label":"Blue","description":"Cool"}]}]},"tool_use_id":"toolu_'"$turn"'"}}'
      IFS= read -r answer
      reply "answer: $(field 'Which color?' "$answer")"
      continue
      ;;
    PLAN*)
      echo '{"type":"control_request","request_id":"perm_'"$turn"'","request":{"subtype":"can_use_tool","tool_name":"ExitPlanMode","input":{"plan":"1. Write the code"},"tool_use_id":"toolu_'"$turn"'"}}'
      IFS= read -r answer
      case "$answer" in
        *'"behavior":"allow"'*) reply "plan approved: $(field mode "$answer")" ;;
        *) reply "keep planning: $(field message "$answer")" ;;
      esac
      continue
      ;;
    CANCELASK*)
      echo '{"type":"control_request","request_id":"perm_'"$turn"'","request":{"subtype":"can_use_tool","tool_name":"Bash","input":{"command":"ls"},"tool_use_id":"toolu_'"$turn"'"}}'
      echo '{"type":"control_cancel_request","request_id":"perm_'"$turn"'"}'
      reply "cancelled"
      continue
      ;;
    CRASH*)
      echo "fake claude crashed" >&2
      exit 3
      ;;
    WRITE:*)
      file="${prompt#WRITE:}"
      echo "written" > "$file"
      echo '{"type":"assistant","message":{"role":"assistant","content":[{"type":"tool_use","id":"toolu_'"$turn"'","name":"Write","input":{"file_path":"'"$(pwd)/$file"'","content":"written"}}]},"session_id":"'"$session"'"}'
      echo '{"type":"user","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"toolu_'"$turn"'","content":"File created"}]},"session_id":"'"$session"'"}'
      ;;
  esac
  echo '{"type":"assistant","message":{"role":"assistant","content":[{"type":"text","text":"echo: '"$prompt"'"}]},"session_id":"'"$session"'"}'
  echo '{"type":"result","subtype":"success","is_error":false,"total_cost_usd":0.0'"$turn"',"usage":{"input_tokens":10,"output_tokens":5},"result":"echo: '"$prompt"'","session_id":"'"$session"'"}'
done
exit 0
