# Desktop Architecture

## UI

- React function components with hooks, Vite, strict TypeScript, Vitest and Testing Library.
- Talk to the host only through the typed API client.
- Send `Authorization: Bearer <token>` on every request.
- Use `fetch` and `ReadableStream` for SSE because `EventSource` cannot send authorization headers.
- Port and token come from a Tauri command.
- Keep TypeScript API types synchronized with `backend/src/Laneforge.Contracts`.
- One component per file, except shadcn-generated files under `ui/src/components/ui/`.
- Tailwind runs without preflight. Convert older plain-CSS views when touching them.

## Tauri shell

- Keep Rust minimal. Business logic belongs in `Laneforge.App`, behind `Laneforge.Server`.
- Rust owns sidecar startup, port/token handoff, window, tray, notifications and updates.
- The sidecar is `Laneforge.Server`, bundled as `laneforge-host`. `LANEFORGE_DATA_DIR` overrides its data folder.
- Bundle the sidecar through `tauri-plugin-shell` and `bundle.externalBin`.
- macOS bundles an `.app`. Windows bundles a per-user NSIS installer through `tauri.windows.conf.json`: run `scripts/build-sidecar.ps1`, then `cd desktop/ui && pnpm tauri build`. The native SQLite library ships next to the sidecar on both platforms.
- One app instance runs at a time; a second start focuses the existing window and exits.
- Build the native app menu on macOS only. WebView2 browser accelerator keys are off in release builds and on in debug builds.
- When the sidecar does not exit after stdin closes, stop it with `kill -9` on macOS and `taskkill /F` on Windows.
- Generate the token per start and pass it through the environment. The sidecar exits when stdin closes.
- In debug builds, connect to an existing host when `LANEFORGE_DEV_HOST_PORT` and `LANEFORGE_TOKEN` are set.
- Resolve `claude` and `codex` through the login shell or configured Settings paths because GUI apps receive a minimal `PATH`.
