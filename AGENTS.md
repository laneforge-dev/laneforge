# Laneforge

Laneforge is a local-only desktop app for macOS and Windows for monitoring and controlling Claude Code and Codex agents across isolated Git worktrees.

## Rules

- Follow the [change workflow](docs/agents/workflow.md#change-workflow) for every change, including small fixes and follow-ups. Edit nothing before the user explicitly approves the plan.
- Commit, push or open a pull request only when the user asks. The [pull request gate](docs/agents/workflow.md#pull-request-gate) must be met.
- Prefix every external shell command with `rtk`; shell builtins are exempt. See [tooling](docs/agents/tooling.md#rtk).
- Use `pnpm` for `desktop/ui`; never npm or yarn.
- Write documentation, code and user-facing copy in English.
- Write no code comments. Names and structure carry the meaning; reasons belong in the docs, the issue or the commit.
- Use terse output for every response: answer first, omit filler and repetition, and keep every technical fact needed to act. Expand only when the user requests detail. This applies until the user says `normal mode`.
- Preserve the local-only privacy model: no account, no telemetry, no data sent to a Laneforge service.
- Keep upstream agent schemas under `.agent-schemas/<vendor>/<version>/` (git-ignored). Fetch a schema only when that version folder is absent or empty, or when a newer upstream version exists. Add a new version folder; never overwrite an existing one.

## Checks

Before a commit or push, run the checks of every area the change touches. Run all areas locally only when a change crosses them (contracts or host API used by the UI, scripts, CI workflow) or when the user asks.

| Area | Run from | Command |
|---|---|---|
| Backend | root | `rtk dotnet build backend/Laneforge.slnx` |
| | root | `rtk dotnet run --project backend/tools/Laneforge.Migrations -- check` (once before: `rtk dotnet tool restore`) |
| | root | `rtk bypass dotnet test --solution backend/Laneforge.slnx` |
| UI | `desktop/ui` | `rtk pnpm lint` |
| | `desktop/ui` | `rtk pnpm test` |
| | `desktop/ui` | `rtk pnpm build` |
| | `desktop/ui` | `rtk pnpm build-storybook` |
| UI flow changed | `desktop/ui` | `rtk pnpm test:e2e` |
| Host and UI together | `desktop/ui` | `rtk pnpm test:e2e:real` |
| Rust shell | root | `rtk cargo check --manifest-path desktop/shell/Cargo.toml` |
| | root | `rtk cargo test --manifest-path desktop/shell/Cargo.toml` |

Browser tests, including the Storybook project of `pnpm test`, need `rtk pnpm test:e2e:install` once.

On a pull request, CI runs only the jobs its files can affect, each on one system and none on macOS. After a merge, `main` runs everything on Windows and macOS. See [CI](docs/agents/testing.md#ci). CI does not run `cargo test`.

Run the full development app with `rtk sh scripts/dev.sh` (Windows: `rtk pwsh -File scripts/dev.ps1`). Its data persists in `~/.laneforge-dev/data`; `--clear` (Windows: `-Clear`) starts with an empty database.

## Where to read

Read the file for your task before planning.

| Task | File |
|---|---|
| Any change: planning, approval, commits, pull requests | [workflow](docs/agents/workflow.md) |
| Create, structure or label an issue | [issue tracker](docs/agents/issue-tracker.md) |
| Name something in code, copy or an issue | [glossary](docs/agents/glossary.md) |
| Check what the app can do today | [features](docs/features.md) |
| .NET backend, CLI, plugins | [backend/AGENTS.md](backend/AGENTS.md) |
| React UI, Tauri shell | [desktop/AGENTS.md](desktop/AGENTS.md) |
| Write or run tests | [testing](docs/agents/testing.md) |
| Browser tests, fake agents | [end-to-end tests](docs/agents/e2e.md) |
| Performance, benchmarks | [benchmarks](docs/agents/benchmarks.md) |
| RTK, sandbox, skills | [tooling](docs/agents/tooling.md) |
