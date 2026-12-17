# Desktop

Rules for `desktop/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

- Run `pnpm` from `ui/` and use the latest pnpm; the version is not pinned.
- UI dev server: `cd ui && rtk pnpm dev`
- UI tests: `cd ui && rtk pnpm test`
- UI build/typecheck: `cd ui && rtk pnpm build`
- README screenshots: `cd ui && rtk pnpm screenshots` (real UI, mocked host, demo data in `ui/screenshots/demoData.ts`, output in `../docs/assets/`)
- Website screenshots: `cd ui && rtk pnpm screenshots:website` (full-window 1104×621 at 2×; set `SCREENSHOT_DIR` to the website checkout's `src/assets/`)
- Rust shell: `rtk cargo check --manifest-path shell/Cargo.toml`
- Full development app: `rtk sh ../scripts/dev.sh` (Windows: `rtk pwsh -File ../scripts/dev.ps1`); data persists in `~/.laneforge-dev/data`, `--clear` (Windows: `-Clear`) starts with an empty database
- Bundled sidecar development: `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`), then `cd ui && rtk pnpm tauri dev`

- Design sync: before UI design work read [UI design](../docs/agents/ui-design.md). The tagged `laneforge-design` snapshot lives in `ui/src/design/`; update it only with `rtk sh ../scripts/sync-design.sh <tag>` (Windows: `rtk pwsh -File ../scripts/sync-design.ps1 <tag>`).

Read [desktop architecture](../docs/agents/desktop.md) for desktop work and [UI design](../docs/agents/ui-design.md) for UI changes.
