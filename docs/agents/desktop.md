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

- Keep Rust minimal. Business logic belongs in `Laneforge.Host`.
- Rust owns sidecar startup, port/token handoff, window, tray, notifications and updates.
- Bundle the sidecar through `tauri-plugin-shell` and `bundle.externalBin`.
- Generate the token per start and pass it through the environment. The sidecar exits when stdin closes.
- In debug builds, connect to an existing host when `LANEFORGE_DEV_HOST_PORT` and `LANEFORGE_TOKEN` are set.
- Resolve `claude` and `codex` through the login shell or configured Settings paths because GUI apps receive a minimal `PATH`.
