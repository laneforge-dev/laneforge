#!/bin/sh
set -eu

repo_url="https://github.com/laneforge-dev/laneforge-design.git"
root=$(cd "$(dirname "$0")/.." && pwd)
target="$root/desktop/ui/src/design"
version_file="$target/VERSION"

usage() {
  echo "usage: scripts/sync-design.sh [--check | --quiet-check | --verify | <tag>]" >&2
  exit 2
}

reachable() {
  GIT_TERMINAL_PROMPT=0 git ls-remote --exit-code "$repo_url" HEAD >/dev/null 2>&1
}

latest_tag() {
  GIT_TERMINAL_PROMPT=0 git ls-remote --tags --refs "$repo_url" 'v*' 2>/dev/null \
    | sed 's|.*refs/tags/||' \
    | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' \
    | sed 's/^v//' \
    | sort -t. -k1,1n -k2,2n -k3,3n \
    | tail -n 1 \
    | sed 's/^/v/'
}

current_tag() {
  if [ -f "$version_file" ]; then tr -d '[:space:]' < "$version_file"; fi
}

materialize() {
  tag=$1
  dest=$2
  work=$(mktemp -d)
  GIT_TERMINAL_PROMPT=0 git -c core.autocrlf=false -c advice.detachedHead=false clone --quiet --depth 1 --branch "$tag" "$repo_url" "$work/src"
  rm -rf "$dest"
  mkdir -p "$dest"
  cp -R "$work/src/css" "$work/src/fonts" "$dest/"
  rm -f "$dest/css/index.css"
  for f in LICENSE LICENSE.md NOTICE; do
    if [ -f "$work/src/$f" ]; then cp "$work/src/$f" "$dest/"; fi
  done
  printf '%s\n' "$tag" > "$dest/VERSION"
  rm -rf "$work"
}

check() {
  quiet=$1
  latest=$(latest_tag || true)
  current=$(current_tag)
  if [ -z "$latest" ]; then
    [ "$quiet" = 1 ] || echo "design sync check skipped: laneforge-design not reachable"
    return 0
  fi
  if [ "$current" = "$latest" ]; then
    [ "$quiet" = 1 ] || echo "design up to date: $current"
    return 0
  fi
  echo "design behind: ${current:-none} -> $latest. Run: rtk sh scripts/sync-design.sh $latest"
  return 1
}

verify() {
  if ! reachable; then
    echo "design verify skipped: laneforge-design not reachable"
    return 0
  fi
  current=$(current_tag)
  if [ -z "$current" ]; then
    echo "design verify failed: desktop/ui/src/design/VERSION is missing"
    return 1
  fi
  tmp=$(mktemp -d)
  materialize "$current" "$tmp/design"
  if diff -r "$tmp/design" "$target" >"$tmp/diff" 2>&1; then
    rm -rf "$tmp"
    echo "design matches laneforge-design $current"
    return 0
  fi
  echo "design verify failed: desktop/ui/src/design differs from laneforge-design $current. Run: rtk sh scripts/sync-design.sh $current"
  head -n 40 "$tmp/diff"
  rm -rf "$tmp"
  return 1
}

sync() {
  tag=$1
  materialize "$tag" "$target"
  count=$(find "$target" -type f | wc -l | tr -d ' ')
  echo "synced laneforge-design $tag: $count files in desktop/ui/src/design"
}

case "${1:-}" in
  --check) check 0 ;;
  --quiet-check) check 1 || true ;;
  --verify) verify ;;
  -h|--help|"") usage ;;
  -*) usage ;;
  *) sync "$1" ;;
esac
