#!/bin/sh
FAKE_CODEX_ACCOUNT=chatgpt exec "$(dirname "$0")/fake-codex.sh" "$@"
