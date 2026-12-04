#!/bin/sh
if [ "$1" = "--version" ]; then
  echo "gh version 2.63.0 (2026-11-01)"
  echo "https://github.com/cli/cli/releases/tag/v2.63.0"
  exit 0
fi
if [ "$1" = "auth" ] && [ "$2" = "status" ]; then
  echo "Logged in to github.com" >&2
  exit 0
fi
exit 1
