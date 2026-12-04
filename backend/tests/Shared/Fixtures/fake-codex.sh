#!/bin/sh
if [ "$1" = "--version" ]; then
  echo "codex-cli 0.74.0"
  exit 0
fi
if [ "$1" != "app-server" ]; then
  echo "expected app-server" >&2
  exit 2
fi
echo "fake codex started" >&2
thread="fake-thread-$$"
turn=0
total_in=0
total_out=0
field() {
  printf '%s' "$1" | sed -n "s/.*\"$2\":\"\([^\"]*\)\".*/\1/p"
}
while IFS= read -r line; do
  id=$(printf '%s' "$line" | sed -n 's/^{"id":\([0-9]*\),.*/\1/p')
  method=$(field "$line" method)
  case "$method" in
    initialize)
      echo '{"id":'"$id"',"result":{"userAgent":"fake","codexHome":"/tmp","platformFamily":"unix","platformOs":"macos"}}'
      ;;
    initialized)
      ;;
    account/read)
      if [ -n "$FAKE_CODEX_ACCOUNT" ]; then
        echo '{"id":'"$id"',"result":{"account":{"type":"'"$FAKE_CODEX_ACCOUNT"'"},"requiresOpenaiAuth":true}}'
      else
        echo '{"id":'"$id"',"result":{"account":null,"requiresOpenaiAuth":true}}'
      fi
      ;;
    thread/start)
      echo '{"id":'"$id"',"result":{"model":"gpt-5-codex","thread":{"id":"'"$thread"'","cwd":"'"$(pwd)"'"},"sandbox":"'"$(field "$line" sandbox)"'","approvalPolicy":"'"$(field "$line" approvalPolicy)"'"}}'
      echo '{"method":"thread/started","params":{"thread":{"id":"'"$thread"'"}}}'
      ;;
    thread/resume)
      thread=$(field "$line" threadId)
      if [ "$thread" = "active-writer-thread" ]; then
        printf '\033[31mactive writer conflict\033[0m\n' >&2
        echo '{"id":'"$id"',"error":{"code":-32000,"message":"thread active-writer-thread already has an active writer"}}'
      else
        echo '{"id":'"$id"',"result":{"thread":{"id":"'"$thread"'","cwd":"'"$(pwd)"'"}}}'
      fi
      ;;
    thread/fork)
      source=$(field "$line" threadId)
      thread="forked-$source"
      echo '{"id":'"$id"',"result":{"thread":{"id":"'"$thread"'","cwd":"'"$(pwd)"'"}}}'
      ;;
    turn/interrupt)
      echo '{"id":'"$id"',"result":{}}'
      ;;
    turn/start)
      turn=$((turn + 1))
      turn_id="turn-$turn"
      text=$(field "$line" text)
      echo '{"id":'"$id"',"result":{"turn":{"id":"'"$turn_id"'","items":[],"status":"inProgress"}}}'
      echo '{"method":"turn/started","params":{"threadId":"'"$thread"'","turn":{"id":"'"$turn_id"'","items":[],"status":"inProgress"}}}'
      case "$text" in
        CRASH*)
          echo "fake codex crashed" >&2
          exit 3
          ;;
        HANG*)
          continue
          ;;
        APPROVEFILE*)
          echo '{"id":"file-900","method":"item/fileChange/requestApproval","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","itemId":"patch-1","startedAtMs":1,"grantRoot":"/outside","reason":"write generated files"}}'
          IFS= read -r answer
          decision=$(field "$answer" decision)
          echo '{"method":"item/completed","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","completedAtMs":1,"item":{"type":"agentMessage","id":"approval-result","text":"decision: '"$decision"'"}}}'
          ;;
        APPROVE*)
          echo '{"id":900,"method":"item/commandExecution/requestApproval","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","itemId":"cmd-1","startedAtMs":1,"command":"rm -rf build","cwd":"'"$(pwd)"'","reason":"remove generated output"}}'
          IFS= read -r answer
          decision=$(field "$answer" decision)
          status="declined"
          if [ "$decision" = "accept" ] || [ "$decision" = "acceptForSession" ]; then
            status="completed"
          fi
          echo '{"method":"item/completed","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","completedAtMs":1,"item":{"type":"commandExecution","id":"cmd-1","command":"rm -rf build","commandActions":[],"cwd":"'"$(pwd)"'","status":"'"$status"'","aggregatedOutput":"'"$decision"'","exitCode":null}}}'
          ;;
        WRITE:*)
          file="${text#WRITE:}"
          echo "written" > "$file"
          echo '{"method":"item/completed","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","completedAtMs":1,"item":{"type":"fileChange","id":"patch-'"$turn"'","status":"completed","changes":[{"path":"'"$(pwd)/$file"'","kind":{"type":"add"},"diff":"+written"}]}}}'
          ;;
      esac
      echo '{"method":"item/completed","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","completedAtMs":1,"item":{"type":"agentMessage","id":"msg-'"$turn"'","text":"echo: '"$text"'"}}}'
      total_in=$((total_in + 100))
      total_out=$((total_out + 20))
      echo '{"method":"thread/tokenUsage/updated","params":{"threadId":"'"$thread"'","turnId":"'"$turn_id"'","tokenUsage":{"total":{"inputTokens":'"$total_in"',"outputTokens":'"$total_out"',"cachedInputTokens":0,"reasoningOutputTokens":0,"totalTokens":0},"last":{"inputTokens":100,"outputTokens":20,"cachedInputTokens":0,"reasoningOutputTokens":0,"totalTokens":0}}}}'
      echo '{"method":"turn/completed","params":{"threadId":"'"$thread"'","turn":{"id":"'"$turn_id"'","items":[],"status":"completed"}}}'
      ;;
    *)
      if [ -n "$id" ]; then
        echo '{"id":'"$id"',"error":{"code":-32601,"message":"unknown method"}}'
      fi
      ;;
  esac
done
exit 0
