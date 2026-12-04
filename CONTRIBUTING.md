# Contributing

Thanks for helping improve Laneforge. The current release supports macOS 13 and later; Windows support is planned.

## Before you start

- Search existing issues and pull requests before opening a duplicate.
- Use the issue forms for reproducible bugs and feature proposals.
- Small documentation fixes and narrowly scoped corrections can go directly to a pull request.
- Discuss larger features, architectural changes, new dependencies, and privacy-sensitive behavior in an issue before implementation.
- Report vulnerabilities privately as described in [SECURITY.md](SECURITY.md). Do not open a public security issue.

## Development setup

Install Git, the .NET 10 SDK, Rust, Node.js, and pnpm. Then run:

```bash
./install.sh
```

Start the full development app:

```bash
./scripts/dev.sh
```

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

## Verification

Run the checks relevant to your change:

```bash
# Backend
dotnet build backend/Laneforge.slnx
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

If a check cannot run in your environment, explain why in the pull request. Do not mark an unrun check as passing.

## Pull requests

Keep each pull request focused. Its description should include:

- The problem being solved and any related issue.
- The chosen solution and important trade-offs.
- Tests and manual verification performed.
- Screenshots or recordings for visible UI changes.
- Follow-up work intentionally left out of scope.

Maintainers may ask for a change to be split when unrelated work is bundled together.
