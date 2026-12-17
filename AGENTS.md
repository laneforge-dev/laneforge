# Laneforge

Laneforge is a local-only desktop app for macOS and Windows for monitoring and controlling Claude Code and Codex agents across isolated Git worktrees.

## Essentials

- Use `pnpm` for `desktop/ui`; never npm or yarn.
- Keep documentation, code and user-facing copy in English.
- Before editing, present a plan and wait for explicit approval, including for small fixes and follow-ups.
- Prefix every external shell command with `rtk`; shell builtins are exempt.
- Commit or push only when the user asks.
- Use terse output for every response: answer first, omit filler and repetition, and keep every technical fact needed to act. Expand only when the user requests detail. This applies until the user says `normal mode`.
- For agent integrations, keep upstream schemas under `.agent-schemas/<vendor>/<version>/`. Fetch a schema only when that version folder is absent or empty, or when a newer upstream version exists; create a new version folder instead of overwriting an existing one.

## Verification

Run the checks for the changed area after each change and before a requested commit or push. CI runs the full matrix on every pull request. Run the full matrix locally only when a change crosses areas (contracts or host API used by the UI, scripts, CI workflow) or when the user asks.

- Backend: build + backend tests
- UI: UI tests + UI build; UI E2E when UI flows change
- Host and UI together: add real E2E
- Rust shell: `cargo check`

Run `pnpm` from `desktop/ui`. The pnpm version is not pinned: use the latest one, as CI does. `scripts/update-pnpm.sh` and `scripts/update-pnpm.ps1` update it.

- Backend build: `rtk dotnet build backend/Laneforge.slnx`
- Backend tests: `rtk bypass dotnet test --solution backend/Laneforge.slnx`
- UI tests: `cd desktop/ui && rtk pnpm test`
- UI E2E tests: `cd desktop/ui && rtk pnpm test:e2e` (requires `rtk pnpm test:e2e:install` once)
- Real E2E (real host, fake agents): `cd desktop/ui && rtk pnpm test:e2e:real` (see [real E2E tests](docs/agents/e2e-real.md))
- UI build/typecheck: `cd desktop/ui && rtk pnpm build`
- Rust shell: `rtk cargo check --manifest-path desktop/shell/Cargo.toml`
- Full development app: `rtk sh scripts/dev.sh` (Windows: `rtk pwsh -File scripts/dev.ps1`); data persists in `~/.laneforge-dev/data`, `--clear` (Windows: `-Clear`) starts with an empty database

## Detailed guidance

- [Workflow and Git](docs/agents/workflow.md)
- [Tooling and skills](docs/agents/tooling.md)
- [.NET backend](backend/AGENTS.md)
- [Desktop app](desktop/AGENTS.md)

## Agent skills

### Issue tracker

Specs and tickets live in GitHub Issues for `laneforge-dev/laneforge`. See [issue tracker guidance](docs/agents/issue-tracker.md).

### Triage labels

Use the standard Matt Pocock triage roles. See [triage labels](docs/agents/triage-labels.md).

### Domain docs

Use the single-context glossary and ADR layout. See [domain documentation](docs/agents/domain.md).
