<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/laneforge-logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/laneforge-logo-light.svg">
    <img src="docs/assets/laneforge-logo-light.svg" alt="Laneforge" width="620">
  </picture>
</p>

<p align="center"><strong>Calm, local control for Claude Code and Codex agents working in parallel.</strong></p>

<p align="center">
  <a href="https://github.com/laneforge-dev/laneforge/actions/workflows/ci.yml"><img src="https://github.com/laneforge-dev/laneforge/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-Apache--2.0-blue.svg" alt="Apache-2.0 license"></a>
  <a href="#requirements"><img src="https://img.shields.io/badge/platform-macOS%2013%2B%20%7C%20Windows%2011%20x64-black.svg" alt="macOS 13 or later and Windows 11 x64"></a>
  <a href="https://laneforge.dev"><img src="https://img.shields.io/badge/website-laneforge.dev-3b82f6.svg" alt="Laneforge website"></a>
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#what-you-get">Features</a> ·
  <a href="#development">Development</a> ·
  <a href="https://laneforge.dev">Website</a> ·
  <a href="PRIVACY.md">Privacy</a> ·
  <a href="CONTRIBUTING.md">Contributing</a>
</p>

Laneforge keeps parallel AI coding calm and local. Every task becomes an isolated lane, Claude Code and Codex work on them side by side, and you step in only when an agent needs you. Each page answers one question, with little text and fluid interaction.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/home-dark.png">
  <img src="docs/assets/home-light.png" alt="Home with five lanes across two repositories; retry-policy waits for a command approval, rate-limits has a response ready, the others are running or idle">
</picture>

## What you get

1. **Tasks become lanes.** Each task gets its own lane: an `lf/` branch with its own worktree, so the main checkout stays untouched.
2. **Agents in parallel.** Run Claude Code and Codex at the same time, each isolated in its lane.
3. **Home shows what needs you.** Approvals, questions and finished responses from every lane, in one list.
4. **Chat like inside the agent.** Tool steps stay readable, approvals sit right above the composer, and you switch model and effort in place.
5. **Catch conflicts early.** Overlap shows which lanes change the same files before their branches collide.
6. **From lane to pull request.** Update from base, push, open a pull request and merge, all from the lane.

**More:** import and take over sessions started in a terminal · agent outputs (images and files) with preview · usage limits meter in the rail · archive and delete lanes · light, dark or system appearance with an accent color. Details: [docs/features.md](docs/features.md).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/lane-chat-dark.png">
  <img src="docs/assets/lane-chat-light.png" alt="Lane chat of retry-policy: expanded tool steps (Grep, Read, Edit, Bash), an approval card for an integration test command above the composer, and the Claude · Opus 5.5 · High model picker">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/tasks-dark.png">
  <img src="docs/assets/tasks-light.png" alt="Tasks board with Backlog, To do, In progress, Review and Done columns; task cards show labels, checklist progress and the status of their linked lanes">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/overlap-dark.png">
  <img src="docs/assets/overlap-light.png" alt="Overlap tab of the api-gateway repository: oauth-refresh and retry-policy edit the same lines of src/http/client.ts and different places of src/auth/errors.ts">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/diff-dark.png">
  <img src="docs/assets/diff-light.png" alt="Diff of the oauth-refresh lane: changed-file tree with two files shared with other lanes, the lane's commits, and an inline diff of token.ts">
</picture>

_Screenshots show the app with illustrative demo data. Regenerate them with `pnpm --dir desktop/ui screenshots`._

## Requirements

Laneforge early access runs on macOS 13 or later on Apple Silicon and Intel Macs, and on Windows 11 x64.

| Required tool | Purpose |
|---|---|
| Git | Repository, branch, and worktree management |
| .NET 10 SDK | Local host and CLI builds |
| Rust and Cargo | Tauri desktop shell |
| Node.js | UI toolchain |
| pnpm | UI dependencies and builds |
| Visual Studio Build Tools with "Desktop development with C++" | Rust builds, Windows only |
| Claude Code | Claude agent execution |
| Codex | Codex agent execution and shared terminal sessions |

`./install.sh` on macOS and `.\install.ps1` on Windows check the build tools and print the missing installation steps. They do not check Claude Code and Codex; install the ones you want to use.

## Install

Laneforge currently builds from source.

### macOS

```bash
git clone https://github.com/laneforge-dev/laneforge.git
cd laneforge
./install.sh
open ~/Applications/Laneforge.app
```

The installer creates `~/Applications/Laneforge.app`, `~/.local/bin/laneforge` and `~/.local/bin/laneforge-cli`, and installs the Claude Code and Codex plugins when those tools are present. Local data and agent worktrees go to `~/.laneforge`, created on first start. Run `./install.sh` again to update, or `./install.sh --uninstall` to remove the app and choose whether to keep local data.

### Windows

In PowerShell:

```powershell
git clone https://github.com/laneforge-dev/laneforge.git
cd laneforge
.\install.ps1
```

If PowerShell blocks scripts, run `powershell -ExecutionPolicy Bypass -File .\install.ps1`.

The installer needs no admin rights. It creates `%LOCALAPPDATA%\Laneforge` with a Start menu entry and an uninstaller, `%USERPROFILE%\.local\bin\laneforge-cli.exe`, and `%USERPROFILE%\.laneforge` for local data and agent worktrees, and installs the Claude Code and Codex plugins when those tools are present. Run `.\install.ps1` again to update, or `.\install.ps1 -Uninstall` to remove the app and choose whether to keep local data.

A release build ships as the per-user installer `Laneforge_<version>_x64-setup.exe`. It is not code-signed yet, so Microsoft Defender SmartScreen may show "Windows protected your PC": select **More info**, then **Run anyway**.

### Agent plugins

After updating from a plugin version before 0.3.0, run the installer again to reinstall the agent plugins.

Codex shared terminal sessions use the official app-server daemon. If Laneforge reports a daemon warning, run `codex app-server daemon restart`, then check again.

## How it works

```text
Laneforge desktop
  ├─ Tauri shell
  ├─ React interface ◄── live updates (server-sent events)
  └─ Local .NET host on 127.0.0.1
       ├─ Git branches and worktrees
       ├─ Claude Code and Codex processes
       ├─ Local agent session logs
       ├─ Local SQLite state
       └─ Local blob store for attachments and agent images

Claude Code and Codex plugins
  └─ laneforge-cli: hooks and MCP bridge to the host (internal, not a user tool)
```

The host binds to a random loopback port and protects every route with a per-launch bearer token. Source code, prompts, session data, and costs stay on your machine unless an agent tool sends them elsewhere. See [PRIVACY.md](PRIVACY.md) for the complete data and network behavior.

## Development

```bash
./scripts/dev.sh
```

On Windows, run `.\scripts\dev.ps1`. Development data lives in `~/.laneforge-dev/data`; add `--clear` (Windows: `-Clear`) to start with an empty database. Run `pnpm` from `desktop/ui` with the latest pnpm.

See [CONTRIBUTING.md](CONTRIBUTING.md) for setup, checks, and browser tests, and [docs/](docs/) for features, architecture and agent guides.

## Contributing

Bug reports, feature proposals, documentation improvements, and code contributions are welcome. Start with the [contribution guide](CONTRIBUTING.md), then use the repository's [issue chooser](https://github.com/laneforge-dev/laneforge/issues/new/choose) or open a focused pull request.

## Laneforge repositories

| Repository | Purpose |
|---|---|
| **[`laneforge`](https://github.com/laneforge-dev/laneforge)** | Desktop app, local host, CLI, and agent integrations |
| [`laneforge-website`](https://github.com/laneforge-dev/laneforge-website) | Product website |

## Repository layout

| Path | Contents |
|---|---|
| `backend/` | .NET 10 modules, Native AOT host and CLI, source generators, tools, tests, and benchmarks |
| `desktop/shell/` | Tauri 2 shell, window and tray integration, notifications, and sidecar lifecycle |
| `desktop/ui/` | React, TypeScript, Vite, Tailwind CSS, and shadcn/ui |
| `plugins/` | Claude Code and Codex integrations for externally started sessions |
| `locales/` | Texts for backend codes, shared by the UI and the CLI |
| `docs/` | Features, architecture, and guides for contributors and coding agents |
| `scripts/` | Development, build, benchmark, and measurement scripts |

## Security

Report vulnerabilities through GitHub private vulnerability reporting. See [SECURITY.md](SECURITY.md).

## License

Laneforge is licensed under [Apache-2.0](LICENSE).

Laneforge is an independent project. It is not affiliated with or endorsed by Anthropic or OpenAI. Claude, Claude Code, Codex, and OpenAI are trademarks of their respective owners.
