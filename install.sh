#!/bin/sh
set -eu

root="$(cd "$(dirname "$0")" && pwd)"
app_dir="${LANEFORGE_APP_DIR:-$HOME/Applications}"
bin_dir="${LANEFORGE_BIN_DIR:-$HOME/.local/bin}"
data_dir="${LANEFORGE_DATA_DIR:-$HOME/.laneforge}"
app="$app_dir/Laneforge.app"
old_launcher="$bin_dir/laneforge"
cli="$bin_dir/laneforge-cli"
claude_plugin_dir="$data_dir/plugins/claude-code"
codex_plugin_dir="$data_dir/plugins/codex"
plugin_id="laneforge@laneforge"

safe_directory() {
  label="$1"
  path="$2"
  case "$path" in
    ""|/|"$HOME")
      echo "$label must be a dedicated subdirectory, not '$path'." >&2
      exit 2
      ;;
  esac
}

safe_directory LANEFORGE_APP_DIR "$app_dir"
safe_directory LANEFORGE_BIN_DIR "$bin_dir"
safe_directory LANEFORGE_DATA_DIR "$data_dir"

usage() {
  cat <<'EOF'
Usage: ./install.sh [option]

Builds Laneforge from this repository and installs it for the current user.

Options:
  (none)           Install, or update an existing installation
  --uninstall      Remove the app and the laneforge command, then ask what to do with your data
  --keep-data      With --uninstall: keep ~/.laneforge without asking
  --delete-data    With --uninstall: delete ~/.laneforge without asking
  --help           Show this help

Installs to:
  ~/Applications/Laneforge.app   the app
  ~/.local/bin/laneforge         the command that starts it
  ~/.local/bin/laneforge-cli     radar and agent-listing backend
  ~/.laneforge                   your data (database, agent worktrees), created on first start

If Claude Code or Codex is installed, it also installs the matching Laneforge plugin,
so Laneforge can send messages into sessions you start in a terminal.
EOF
}

ask() {
  printf '%s [y/N] ' "$1"
  read -r answer || answer=""
  case "$answer" in
    y|Y|yes|YES|Yes) return 0 ;;
    *) return 1 ;;
  esac
}

app_running() {
  pgrep -f "$app/Contents/MacOS/" >/dev/null 2>&1
}

check_prerequisites() {
  missing=""
  command -v git >/dev/null 2>&1 || missing="$missing\n  git      xcode-select --install"
  if ! command -v dotnet >/dev/null 2>&1; then
    missing="$missing\n  .NET 10  https://dotnet.microsoft.com/download (SDK 10)"
  elif ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
    missing="$missing\n  .NET 10  SDK 10 not found (dotnet --list-sdks), https://dotnet.microsoft.com/download"
  fi
  command -v cargo >/dev/null 2>&1 || missing="$missing\n  Rust     https://rustup.rs"
  command -v node >/dev/null 2>&1 || missing="$missing\n  Node.js  https://nodejs.org (or nvm)"
  command -v pnpm >/dev/null 2>&1 || missing="$missing\n  pnpm     corepack enable pnpm"

  if [ -n "$missing" ]; then
    printf 'Laneforge needs these tools first:%b\n' "$missing" >&2
    exit 1
  fi
}

install_file() {
  source="$1"
  destination="$2"
  temporary="$destination.new.$$"
  cp "$source" "$temporary"
  chmod +x "$temporary"
  mv -f "$temporary" "$destination"
}

install_app_bundle() {
  built="$1"
  stage="$app_dir/.Laneforge.app.new.$$"
  backup="$app_dir/.Laneforge.app.previous.$$"

  rm -rf "$stage" "$backup"
  ditto "$built" "$stage"
  if [ -d "$app" ]; then
    mv "$app" "$backup"
  fi
  if mv "$stage" "$app"; then
    rm -rf "$backup"
  else
    [ ! -d "$backup" ] || mv "$backup" "$app"
    echo "Installing the app bundle failed; the previous installation was restored." >&2
    exit 1
  fi
}

install_claude_plugin() {
  if ! command -v claude >/dev/null 2>&1; then
    echo "Skipped the Claude Code plugin: the claude command was not found. Run ./install.sh again after installing Claude Code."
    return 0
  fi

  rm -rf "$claude_plugin_dir"
  mkdir -p "$(dirname "$claude_plugin_dir")"
  cp -R "$root/plugins/claude-code" "$claude_plugin_dir"
  mkdir -p "$claude_plugin_dir/laneforge/bin"
  install_file "$cli" "$claude_plugin_dir/laneforge/bin/laneforge-cli"

  claude plugin marketplace remove laneforge >/dev/null 2>&1 || true
  if claude plugin marketplace add "$claude_plugin_dir" >/dev/null \
    && claude plugin install "$plugin_id" --scope user >/dev/null; then
    echo "Installed the Claude Code plugin. Sessions you start from now on can receive messages from Laneforge."
  else
    echo "Installing the Claude Code plugin failed. Laneforge still works, but terminal sessions stay view only." >&2
  fi
}

uninstall_claude_plugin() {
  command -v claude >/dev/null 2>&1 || return 0
  if claude plugin uninstall "$plugin_id" --scope user >/dev/null 2>&1; then
    echo "Removed the Claude Code plugin"
  fi
  claude plugin marketplace remove laneforge >/dev/null 2>&1 || true
  rm -rf "$claude_plugin_dir"
}

codex_command() {
  if command -v codex >/dev/null 2>&1; then
    command -v codex
  elif [ -x /Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex ]; then
    printf '%s\n' /Applications/ChatGPT.app/Contents/Resources/codex-cli/bin/codex
  fi
}

install_codex_plugin() {
  codex="$(codex_command || true)"
  if [ -z "$codex" ]; then
    echo "Skipped the Codex plugin: the codex command was not found. Run ./install.sh again after installing Codex."
    return 0
  fi

  rm -rf "$codex_plugin_dir"
  mkdir -p "$(dirname "$codex_plugin_dir")"
  cp -R "$root/plugins/codex" "$codex_plugin_dir"
  mkdir -p "$codex_plugin_dir/laneforge/bin"
  install_file "$cli" "$codex_plugin_dir/laneforge/bin/laneforge-cli"

  "$codex" plugin remove "$plugin_id" >/dev/null 2>&1 || true
  "$codex" plugin marketplace remove laneforge >/dev/null 2>&1 || true
  if "$codex" plugin marketplace add "$codex_plugin_dir" >/dev/null \
    && "$codex" plugin add "$plugin_id" >/dev/null; then
    if "$cli" codex trust-hooks "$codex" "$root" >/dev/null 2>&1; then
      echo "Installed the Codex plugin. Sessions you start from now on can receive messages from Laneforge."
    else
      echo "Installed the Codex plugin. Review and trust the Laneforge hooks with /hooks in Codex."
    fi
  else
    echo "Installing the Codex plugin failed. Laneforge still works, but terminal Codex sessions stay view only." >&2
  fi
}

uninstall_codex_plugin() {
  codex="$(codex_command || true)"
  if [ -n "$codex" ]; then
    if [ -x "$cli" ] && ! "$cli" codex untrust-hooks "$codex" "$root" >/dev/null 2>&1; then
      echo "Could not remove the Laneforge hook trust entries. Remove them with /hooks in Codex."
    fi
    if "$codex" plugin remove "$plugin_id" >/dev/null 2>&1; then
      echo "Removed the Codex plugin"
    fi
    "$codex" plugin marketplace remove laneforge >/dev/null 2>&1 || true
  fi
  rm -rf "$codex_plugin_dir"
}

install() {
  if [ "$(uname -s)" != "Darwin" ]; then
    echo "Laneforge v1 runs on macOS only." >&2
    exit 1
  fi

  check_prerequisites

  case "$(uname -m)" in
    arm64) rid="osx-arm64" ;;
    x86_64) rid="osx-x64" ;;
    *) echo "Unsupported Mac architecture: $(uname -m)" >&2; exit 1 ;;
  esac

  if app_running; then
    echo "Laneforge is running. Quit it (tray icon > Quit) and run ./install.sh again." >&2
    exit 1
  fi

  if [ -d "$app" ]; then
    echo "Updating the existing installation in $app."
  fi
  if [ -d "$data_dir" ]; then
    echo "Found existing data in $data_dir. Laneforge will keep using it."
  fi

  echo "Installing UI dependencies..."
  (cd "$root/desktop/ui" && pnpm install --frozen-lockfile)

  echo "Building the sidecar (Native AOT)..."
  sh "$root/scripts/build-sidecar.sh"

  echo "Building the CLI (Native AOT)..."
  RID="$rid" sh "$root/scripts/build-cli.sh"

  echo "Building the app..."
  (cd "$root/desktop/ui" && pnpm tauri build --bundles app)

  built="$root/desktop/shell/target/release/bundle/macos/Laneforge.app"
  if [ ! -d "$built" ]; then
    echo "The build did not produce $built." >&2
    exit 1
  fi

  mkdir -p "$app_dir" "$bin_dir"
  install_app_bundle "$built"
  rm -f "$old_launcher"
  install_file "$root/artifacts/cli/$rid/laneforge-cli" "$cli"

  install_claude_plugin
  install_codex_plugin

  echo ""
  echo "Laneforge is installed:"
  echo "  app      $app"
  echo "  command  $cli"
  case ":$PATH:" in
    *":$bin_dir:"*) ;;
    *)
      echo ""
      echo "$bin_dir is not on your PATH. Add this line to ~/.zshrc, then open a new terminal:"
      echo "  export PATH=\"$bin_dir:\$PATH\""
      ;;
  esac
  echo ""
  echo "Open Laneforge from $app_dir. Start Claude Code with Laneforge handoff: laneforge-cli claude"
}

dirty_worktrees() {
  worktrees="$data_dir/worktrees"
  [ -d "$worktrees" ] || return 0
  for repo in "$worktrees"/*; do
    [ -d "$repo" ] || continue
    for lane in "$repo"/*; do
      [ -e "$lane/.git" ] || continue
      if [ -n "$(git -C "$lane" status --porcelain 2>/dev/null)" ]; then
        echo "$lane"
      fi
    done
  done
}

worktree_count() {
  count=0
  if [ -d "$data_dir/worktrees" ]; then
    for lane in "$data_dir"/worktrees/*/*; do
      [ -e "$lane/.git" ] && count=$((count + 1))
    done
  fi
  echo "$count"
}

delete_data() {
  repositories=""
  if [ -d "$data_dir/worktrees" ]; then
    for lane in "$data_dir"/worktrees/*/*; do
      [ -e "$lane/.git" ] || continue
      common="$(git -C "$lane" rev-parse --path-format=absolute --git-common-dir 2>/dev/null || true)"
      [ -n "$common" ] && repositories="$repositories
$common"
    done
  fi

  rm -rf "$data_dir"

  printf '%s\n' "$repositories" | sort -u | while read -r common; do
    [ -n "$common" ] && [ -d "$common" ] || continue
    git --git-dir="$common" worktree prune 2>/dev/null || true
  done
  echo "Deleted $data_dir. Your repositories and branches are unchanged."
}

uninstall() {
  data_mode="$1"

  if app_running; then
    echo "Laneforge is running. Quit it (tray icon > Quit) and run ./install.sh --uninstall again." >&2
    exit 1
  fi

  removed=0
  if [ -d "$app" ]; then
    rm -rf "$app"
    echo "Removed $app"
    removed=1
  fi
  if [ -f "$old_launcher" ]; then
    rm -f "$old_launcher"
    echo "Removed $old_launcher"
    removed=1
  fi
  uninstall_claude_plugin
  uninstall_codex_plugin
  if [ -f "$cli" ]; then
    rm -f "$cli"
    echo "Removed $cli"
    removed=1
  fi
  [ "$removed" -eq 1 ] || echo "Laneforge was not installed."

  if [ ! -d "$data_dir" ]; then
    return 0
  fi

  if [ "$data_mode" = "ask" ]; then
    if [ -t 0 ]; then
      echo ""
      echo "Delete your Laneforge data in $data_dir as well?"
      echo "  database (repositories, agents, history), $(worktree_count) agent worktree(s)"
      echo "  Keep it to pick up where you left off after a reinstall."
      if ask "Delete data?"; then
        data_mode="delete"
      else
        data_mode="keep"
      fi
    else
      data_mode="keep"
    fi
  fi

  if [ "$data_mode" = "keep" ]; then
    echo "Kept $data_dir. A reinstall picks it up again."
    return 0
  fi

  dirty="$(dirty_worktrees)"
  if [ -n "$dirty" ]; then
    echo ""
    echo "These agent worktrees have uncommitted changes that would be lost:"
    printf '%s\n' "$dirty" | sed 's/^/  /'
    echo "Committed work stays in your repositories on the lf/ branches."
    if [ -t 0 ]; then
      if ! ask "Delete them anyway?"; then
        echo "Kept $data_dir."
        return 0
      fi
    else
      echo "Kept $data_dir. Run ./install.sh --uninstall in a terminal to confirm, or commit the changes first." >&2
      exit 1
    fi
  fi

  delete_data
}

mode="install"
data_mode="ask"
for argument in "$@"; do
  case "$argument" in
    --uninstall) mode="uninstall" ;;
    --keep-data) data_mode="keep" ;;
    --delete-data) data_mode="delete" ;;
    --help|-h) usage; exit 0 ;;
    *) echo "Unknown option: $argument" >&2; usage >&2; exit 2 ;;
  esac
done

if [ "$mode" = "install" ] && [ "$data_mode" != "ask" ]; then
  echo "--keep-data and --delete-data only work with --uninstall." >&2
  exit 2
fi

if [ "$mode" = "install" ]; then
  install
else
  uninstall "$data_mode"
fi
