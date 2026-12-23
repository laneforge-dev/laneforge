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

The main scripts have a `.sh` version for macOS and a `.ps1` version for Windows with the same behavior:

| Script | Purpose |
|---|---|
| `install.sh` / `install.ps1` | Build and install the app, `laneforge-cli`, and the agent plugins (`--uninstall` / `-Uninstall` removes them) |
| `scripts/dev.sh` / `scripts/dev.ps1` | Start the full development app on a persistent dev database in `~/.laneforge-dev/data` (`--clear` / `-Clear` starts with an empty one) |
| `scripts/build-cli.sh` / `scripts/build-cli.ps1` | Publish `laneforge-cli` for a runtime identifier |
| `scripts/build-sidecar.sh` / `scripts/build-sidecar.ps1` | Publish the Native AOT host sidecar for the Tauri bundle |
| `scripts/benchmark.sh` / `scripts/benchmark.ps1` | Generate benchmark fixtures and compare backend benchmarks |
| `scripts/update-pnpm.sh` / `scripts/update-pnpm.ps1` | Update pnpm |

The `scripts/measure-*` scripts measure published binaries on the reference Mac; some exist for macOS only.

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

## Where to find what

| Topic | Document |
|---|---|
| What the app does | [Features](docs/features.md) |
| Terms used in code and copy | [Glossary](docs/agents/glossary.md) |
| Backend modules, conventions, settings, migrations | [backend/AGENTS.md](backend/AGENTS.md) |
| UI, design rules, Tauri shell | [desktop/AGENTS.md](desktop/AGENTS.md) |
| Tests and fakes | [Testing](docs/agents/testing.md), [end-to-end tests](docs/agents/e2e.md) |
| Performance | [Benchmarks](docs/agents/benchmarks.md) |

Commands in these documents start with `rtk`. Leave the prefix out.

## Verification

Run the checks relevant to your change:

```bash
# Backend
dotnet tool restore
dotnet build backend/Laneforge.slnx
dotnet run --project backend/tools/Laneforge.Migrations --no-build -- check
dotnet test --solution backend/Laneforge.slnx

# React UI
pnpm --dir desktop/ui lint
pnpm --dir desktop/ui test
pnpm --dir desktop/ui build
pnpm --dir desktop/ui build-storybook

# Browser tests
pnpm --dir desktop/ui test:e2e
pnpm --dir desktop/ui test:e2e:real

# Tauri shell
cargo check --manifest-path desktop/shell/Cargo.toml
cargo test --manifest-path desktop/shell/Cargo.toml
```

Install Playwright's browser once before `pnpm test` and the browser tests:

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

Keep each pull request focused and fill in every section of the template. Changes by maintainers and coding agents also follow the [change workflow](docs/agents/workflow.md#change-workflow) and need an issue.

CI runs only the jobs your changes can affect, on Ubuntu and Windows. The full Windows and macOS matrix runs on `main` after the merge. Maintainers can run it on a pull request with the label `ci:full`.

Maintainers may ask for a change to be split when unrelated work is bundled together.

## Release checklist

Before publishing a release:

- [ ] README screenshots updated when a README view changed (`pnpm --dir desktop/ui screenshots`).
- [ ] Website screenshots updated when a carousel view changed (`pnpm --dir desktop/ui screenshots:website`, see [Website screenshots](#website-screenshots)).
