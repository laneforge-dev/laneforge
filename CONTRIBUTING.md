# Contributing

Thanks for helping improve Laneforge. Laneforge supports macOS 13 and later and Windows 11 (x64).

## Before you start

- Search existing issues and pull requests before opening a duplicate.
- Use the issue forms for reproducible bugs and feature proposals.
- Small documentation fixes and narrowly scoped corrections can go directly to a pull request.
- Discuss larger features, architectural changes, new dependencies, and privacy-sensitive behavior in an issue before implementation.
- Report vulnerabilities privately as described in [SECURITY.md](SECURITY.md). Do not open a public security issue.

## Development setup

Install Git 2.38 or newer, the .NET 10 SDK, Rust, Node.js, and pnpm. The GitHub CLI (`gh`) is optional and only needed for pull request features. Then run:

```bash
./install.sh
```

Start the full development app:

```bash
./scripts/dev.sh
```

On Windows, use the PowerShell twins:

```powershell
.\install.ps1
.\scripts\dev.ps1
```

The development app keeps its data in `~/.laneforge-dev/data`, apart from the installed app's data, so lanes and sessions survive restarts. Run `./scripts/dev.sh --clear` (Windows: `.\scripts\dev.ps1 -Clear`) to start with an empty database.

Every script has a `.sh` version for macOS and a `.ps1` version for Windows with the same behavior:

| Script | Purpose |
|---|---|
| `install.sh` / `install.ps1` | Build and install the app, `laneforge-cli`, and the agent plugins (`--uninstall` / `-Uninstall` removes them) |
| `scripts/dev.sh` / `scripts/dev.ps1` | Start the full development app on a persistent dev database in `~/.laneforge-dev/data` (`--clear` / `-Clear` starts with an empty one) |
| `scripts/build-cli.sh` / `scripts/build-cli.ps1` | Publish `laneforge-cli` for a runtime identifier |
| `scripts/build-sidecar.sh` / `scripts/build-sidecar.ps1` | Publish the Native AOT host sidecar for the Tauri bundle |
| `scripts/sync-design.sh` / `scripts/sync-design.ps1` | Update the `laneforge-design` snapshot to a tag |

Shell scripts are checked out with LF line endings and `.ps1` scripts with CRLF; see `.gitattributes`. On Windows, the Native AOT build needs the Visual Studio C++ build tools.

Use pnpm for `desktop/ui`; do not use npm or Yarn. RTK is part of the maintainer's coding-agent workflow, not a contributor dependency. Run the commands in this guide directly.

## Making changes

1. Fork the repository and create a focused branch from `main`.
2. Make the smallest coherent change that solves the issue.
3. Add or update tests for changed behavior.
4. Update documentation and screenshots when user-visible behavior changes.
5. Run checks for every area you touched.
6. Open a pull request using the repository template.

Keep documentation, code, file names, and user-facing text in English. Preserve the local-only privacy model. Never commit credentials, local databases, logs, build output, or machine-specific paths.

Repository-specific architecture and coding guidance lives in the scoped `AGENTS.md` files and `docs/agents/`. These files primarily guide coding agents but are also useful technical references for contributors.

## Backend structure

The backend is split into Common, Git, Agents, App, Server, CLI and Contracts modules. Dependencies flow from Server and CLI through App to the independent Agents and Git modules, then to Common. See [ADR 0006](docs/adr/0006-backend-module-architecture.md) and the [backend module rules](docs/agents/backend.md#module-rules).

Tests mirror the modules: Common unit tests; Git integration tests; Agents unit and integration tests; App unit and integration tests; Server integration tests; and CLI integration tests. To run the server alone, use `dotnet run --project backend/src/Laneforge.Server` with `LANEFORGE_DATA_DIR` set to a throwaway folder and `LANEFORGE_TOKEN` set to any value; the first output line contains the port. CLI commands live in `backend/src/Laneforge.Cli/Commands/<Command>/`.

Shared test code belongs in `Laneforge.Testing`; benchmarks belong in `Laneforge.Benchmarks`.

Agent protocol fixtures belong in `backend/tests/Laneforge.Testing/Fixtures`. Keep captured upstream schemas in a new `.agent-schemas/<vendor>/<version>/` folder instead of changing an existing version. Run agent benchmarks with `dotnet run -c Release --project backend/tests/Laneforge.Benchmarks -- --local --filter "Laneforge.Benchmarks.Agents.*"` and record results under `backend/benchmarks/results/agents-*.md`.

### Cost insight rules

Add a rule as an `internal sealed class` implementing `ICostInsightRule` in `backend/src/Laneforge.App/Costs/Insights/Rules/`; it is registered automatically. Read only `CostInsightContext`: per session `CostSessionInput` with `CostUsage` and slim `CostActivity` rows (tool category, name, input, file path, result length). Never parse event payloads or call git. Use agent-neutral tool categories, not tool names, so the rule works for every agent. Add a case to `CostInsightRuleTests`.

### Settings

To add a setting, add a property with its default to the group record in `<Area>/Models/` (App: `GeneralSettings` or `AgentsSettings`, Costs: `BudgetSettings`), add the field to the contract (`SettingsContract` and `UpdateSettingsRequest`, or the area's own contract), map it in `SettingsMapping` and `UpdateSettingsHandler`, and add a rule to `UpdateSettingsValidator` when the value can be invalid. A new group is registered by its area with `AddSettingsGroup(name, typeInfo, defaults)` and gets its own JSON file under the settings folder. Never store settings in SQLite.

## Database migrations

The SQLite schema comes from the App entity attributes. After changing them, run `dotnet run --project backend/tools/Laneforge.Migrations -- add <Name>`, review the generated script in `backend/src/Laneforge.App/Persistence/Scripts/`, and commit it. The app applies new scripts at startup and records them in `schema_history`; the CLI never migrates and asks you to start the app when the schema is behind. Never edit a script that has been released.

## Verification

Run the checks relevant to your change:

```bash
# Backend
dotnet tool restore
dotnet build backend/Laneforge.slnx
dotnet run --project backend/tools/Laneforge.Migrations --no-build -- check
dotnet test --solution backend/Laneforge.slnx

# React UI
pnpm --dir desktop/ui test
pnpm --dir desktop/ui build

# Browser tests
pnpm --dir desktop/ui test:e2e
pnpm --dir desktop/ui test:e2e:real

# Tauri shell
cargo check --manifest-path desktop/shell/Cargo.toml
```

Install Playwright's browser once before browser tests:

```bash
pnpm --dir desktop/ui test:e2e:install
```

### README screenshots

When a change alters a view shown in the README, regenerate the screenshots:

```bash
pnpm --dir desktop/ui screenshots
```

The command renders the real UI against a mocked host with the demo data in `desktop/ui/screenshots/demoData.ts` and writes every dark and light image to `docs/assets/`. It needs the Playwright browser from `test:e2e:install`.

### Website screenshots

The carousel on [laneforge.dev](https://laneforge.dev) uses full-window captures of the same UI: a 1104×621 window at 2× scale, so every slide is a 2208×1242 PNG in dark and light. Regenerate them into the website checkout:

```bash
SCREENSHOT_DIR=/path/to/laneforge-website/src/assets pnpm --dir desktop/ui screenshots:website
```

Without `SCREENSHOT_DIR` the images land in `desktop/ui/website-screenshots/`. Open a pull request in `laneforge-website` with them.

If a check cannot run in your environment, explain why in the pull request. Do not mark an unrun check as passing.

## Pull requests

Keep each pull request focused. Its description should include:

- The problem being solved and any related issue.
- The chosen solution and important trade-offs.
- Tests and manual verification performed.
- Screenshots or recordings for visible UI changes.
- Follow-up work intentionally left out of scope.

Maintainers may ask for a change to be split when unrelated work is bundled together.

## Release checklist

Before publishing a release:

- [ ] README screenshots updated when a README view changed (`pnpm --dir desktop/ui screenshots`).
- [ ] Website screenshots updated when a carousel view changed (`pnpm --dir desktop/ui screenshots:website`, see [Website screenshots](#website-screenshots)).
