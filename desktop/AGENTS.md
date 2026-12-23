# Desktop

Rules for `desktop/`. The root [AGENTS.md](../AGENTS.md) also applies.

## Modules

| Folder | Contents |
|---|---|
| `ui/src` | React UI |
| `ui/e2e`, `ui/e2e-real` | [End-to-end tests](../docs/agents/e2e.md) |
| `ui/bench`, `ui/benchmarks` | [Benchmarks](../docs/agents/benchmarks.md#ui) and their results |
| `ui/screenshots` | Screenshots for the README and the website |
| `shell` | Tauri shell in Rust |

## Commands

Run from `desktop/ui`:

| Purpose | Command |
|---|---|
| UI dev server, without a host | `rtk pnpm dev` |
| Storybook | `rtk pnpm storybook` |
| Lint | `rtk pnpm lint` |
| Tests | `rtk pnpm test`, or `rtk pnpm test --project unit <path>` for one file |
| Type check and build | `rtk pnpm build` |
| README screenshots into `docs/assets/` | `rtk pnpm screenshots` |
| Website screenshots into `$SCREENSHOT_DIR` | `rtk pnpm screenshots:website` |
| Build the bundled sidecar, then run the app | `rtk pnpm sidecar`, then `rtk pnpm tauri dev` |

The screenshots use the real UI with a mocked host and the demo data in `ui/screenshots/demoData.ts`. Regenerate them when a view they show changes.

## Where to read

| Task | File |
|---|---|
| Any UI code: folders, state, events, routing, a new feature | [architecture](../docs/agents/desktop/architecture.md) |
| Anything visible | [UI design](../docs/agents/desktop/ui-design.md) |
| Text, dates, numbers | [i18n](../docs/agents/desktop/i18n.md) |
| Rust, window, tray, menu, sidecar | [shell](../docs/agents/desktop/shell.md) |
| Change what the host sends | [endpoint checklist](../docs/agents/backend/architecture.md#extending) |
