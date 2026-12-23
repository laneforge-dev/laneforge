#!/bin/sh
set -eu

export COREPACK_ENABLE_DOWNLOAD_PROMPT=0
cd "$(dirname "$0")/.."

if pnpm self-update latest >/dev/null 2>&1 \
  || { command -v corepack >/dev/null 2>&1 && corepack install --global pnpm@latest >/dev/null 2>&1; }; then
  echo "Using pnpm $(pnpm --version)."
else
  echo "Could not update pnpm. Continuing with pnpm $(pnpm --version)."
fi
