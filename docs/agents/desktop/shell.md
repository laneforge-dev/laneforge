# Tauri shell

## Purpose

`desktop/shell` starts the host and owns what a web page cannot: window, tray, native menu, app lifetime. Keep Rust minimal; business logic belongs in `Laneforge.App`.

## Sidecar

1. The shell creates a random token per start and passes it to `laneforge-host` through the environment.
2. The host prints its port on stdout, see [server](../backend/server.md#start-and-stop).
3. The shell keeps port and token, emits `host-ready`, and answers the command `host_connection`.
4. If the host ends, the shell emits `host-exited` and the UI offers a restart.
5. On quit the shell closes stdin and waits. If the host does not exit in time, the shell kills it.

Debug builds connect to a running host instead when `LANEFORGE_DEV_HOST_PORT` and `LANEFORGE_TOKEN` are set.

GUI apps get a minimal `PATH`. The host therefore finds `claude`, `codex`, `git` and `gh` through known locations, the login shell or the path in Settings; never rely on `PATH` alone.

## Interface to the UI

| Kind | Names |
|---|---|
| Commands | `host_connection`, `restart_app`, `quit_app` |
| Events | `host-ready`, `host-exited`, `menu` |

A new plugin or window function also needs a permission in `capabilities/`, and a new network target a change of the content security policy in `tauri.conf.json`. Keep both as small as possible. The UI sends notifications through the notification plugin. The shell sends only one itself: when the host ended unexpectedly.

## Window and tray

- Closing the window hides it, so agents keep running. Quit from the tray, or on macOS from the app menu, ends the app.
- Only one instance runs. A second start focuses the window.

## Menu

The native menu exists only on macOS. It sends the id of the command as a `menu` event. Ids and shortcuts in `menu.rs` must match `app/appCommands.ts`, except `send-prompt`, which `app/menuCommands.ts` handles; on Windows the web handler covers all shortcuts.

Browser shortcuts of WebView2 are off in release builds.

## Bundles

- macOS: an `.app`. Windows: a per-user NSIS installer, configured in `tauri.windows.conf.json`. The sidecar must be built before `rtk pnpm tauri build`.
- The host is bundled through `externalBin`, and its native SQLite library ships next to it.
