# Desktop

Rules for `desktop/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

- UI dev server: `rtk pnpm --dir ui dev`
- UI tests: `rtk pnpm --dir ui test`
- UI build/typecheck: `rtk pnpm --dir ui build`
- Rust shell: `rtk cargo check --manifest-path shell/Cargo.toml`
- Full development app: `rtk sh ../scripts/dev.sh`
- Bundled sidecar development: `rtk sh ../scripts/build-sidecar.sh`, then `rtk pnpm --dir ui tauri dev`

- Design sync: before UI design work read [UI design](../docs/agents/ui-design.md). The tagged `laneforge-design` snapshot lives in `ui/src/design/`; update it only with `rtk sh ../scripts/sync-design.sh <tag>`.

Read [desktop architecture](../docs/agents/desktop.md) for desktop work and [UI design](../docs/agents/ui-design.md) for UI changes.
