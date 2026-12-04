<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/laneforge-logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/laneforge-logo-light.svg">
    <img src="docs/assets/laneforge-logo-light.svg" alt="Laneforge" width="620">
  </picture>
</p>

<p align="center"><strong>One local cockpit for every Claude Code and Codex agent running across your repositories.</strong></p>

<p align="center">
  <a href="https://github.com/laneforge-dev/laneforge/actions/workflows/ci.yml"><img src="https://github.com/laneforge-dev/laneforge/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-Apache--2.0-blue.svg" alt="Apache-2.0 license"></a>
  <a href="#requirements"><img src="https://img.shields.io/badge/platform-macOS%2013%2B-black.svg" alt="macOS 13 or later"></a>
  <a href="#requirements"><img src="https://img.shields.io/badge/Windows-coming%20soon-5c2d91.svg" alt="Windows support coming soon"></a>
  <a href="https://laneforge.dev"><img src="https://img.shields.io/badge/website-laneforge.dev-3b82f6.svg" alt="Laneforge website"></a>
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#what-laneforge-does">Features</a> ·
  <a href="#development">Development</a> ·
  <a href="https://laneforge.dev">Website</a> ·
  <a href="PRIVACY.md">Privacy</a> ·
  <a href="CONTRIBUTING.md">Contributing</a>
</p>

Laneforge is a local-only desktop app for running, monitoring, and controlling parallel AI coding agents. Each managed agent gets an isolated Git branch and worktree. Sessions started in terminals and other apps appear alongside them.

The current release supports macOS 13 and later on Apple Silicon and Intel Macs. Windows support is on the way.

## What Laneforge does

| Capability | What you get |
|---|---|
| Agent cockpit | See active, waiting, completed, and failed sessions across every registered repository. |
| Managed agents | Start Claude Code or Codex in an isolated branch and worktree, then prompt, interrupt, stop, or continue the session. |
| Observed agents | Follow sessions started outside Laneforge through their local session logs. |
| Conflict Radar | Find lanes changing the same files before their branches collide. Compare each lane's diff in place. |
| Attention queue | Handle approval requests and agent questions from one screen. |
| Cost tracking | Review token use and cost by agent, model, task, repository, and outcome. |
| Personalization | Choose light, dark, or automatic appearance plus separate themes, UI fonts, and code fonts. |

## See it

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/overview.png">
  <img src="docs/assets/overview-light.png" alt="Laneforge cockpit showing parallel Claude Code and Codex sessions">
</picture>

<table>
  <tr>
    <td width="50%">
      <strong>Catch conflicts early</strong><br>
      <sub>Radar maps overlapping files across parallel lanes.</sub><br><br>
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/conflict-radar.png">
        <img src="docs/assets/conflict-radar-light.png" alt="Conflict Radar showing overlapping file changes">
      </picture>
    </td>
    <td width="50%">
      <strong>Review focused diffs</strong><br>
      <sub>Inspect changes, conflicts, commits, and verification together.</sub><br><br>
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/diff.png">
        <img src="docs/assets/diff-light.png" alt="Focused Git diff with conflict context and verification result">
      </picture>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <strong>Track cost and outcomes</strong><br>
      <sub>Break spend down by agent, model, task, and repository.</sub><br><br>
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/costs.png">
        <img src="docs/assets/costs-light.png" alt="Cost dashboard with spend breakdowns">
      </picture>
    </td>
    <td width="50%">
      <strong>Make it yours</strong><br>
      <sub>Pick appearance, theme, UI font, and code font independently.</sub><br><br>
      <picture>
        <source media="(prefers-color-scheme: dark)" srcset="docs/assets/appearance.png">
        <img src="docs/assets/appearance-light.png" alt="Appearance settings with theme and font controls">
      </picture>
    </td>
  </tr>
</table>

Theme families include Laneforge, Catppuccin, Nord, Gruvbox, Tokyo Night, Solarized, and Rosé Pine. UI choices include SF Pro, Inter, Geist, and JetBrains Mono. Code choices include JetBrains Mono, MesloLGS NF, Geist Mono, IBM Plex Mono, Iosevka, and Commit Mono.

_Screenshots use the repository's design-reference mockups and illustrative data._

## Requirements

Laneforge v1 currently runs on macOS 13 or later on Apple Silicon and Intel Macs. Windows support is planned and in progress.

| Required tool | Purpose |
|---|---|
| Git | Repository, branch, and worktree management |
| .NET 10 SDK | Local host and CLI builds |
| Rust and Cargo | Tauri desktop shell |
| Node.js | UI toolchain |
| pnpm | UI dependencies and builds |
| Claude Code or Codex | Agent execution |

`./install.sh` checks these tools and prints the missing installation steps.

## Install

Laneforge currently builds from source.

```bash
git clone https://github.com/laneforge-dev/laneforge.git
cd laneforge
./install.sh
open ~/Applications/Laneforge.app
```

The installer creates:

- `~/Applications/Laneforge.app`
- `~/.local/bin/laneforge-cli`
- `~/.laneforge` for local data and agent worktrees

Start Claude Code with `laneforge-cli claude [args]` to hand an idle terminal session to Laneforge and bring it back with Enter.

Run `./install.sh` again to update. Run `./install.sh --uninstall` to remove the app and choose whether to retain local data.

### Windows

Laneforge runs on Windows 11 (x64). Build and install it from source in PowerShell:

```powershell
git clone https://github.com/laneforge-dev/laneforge.git
cd laneforge
.\install.ps1
```

If PowerShell blocks scripts, run `powershell -ExecutionPolicy Bypass -File .\install.ps1`.

The installer needs no admin rights and creates:

- `%LOCALAPPDATA%\Laneforge`, with a Start menu entry and an uninstaller
- `%USERPROFILE%\.local\bin\laneforge-cli.exe`
- `%USERPROFILE%\.laneforge` for local data and agent worktrees

It also installs the Claude Code and Codex plugins when those tools are present. Run `.\install.ps1` again to update. Run `.\install.ps1 -Uninstall` to remove the app and choose whether to retain local data.

A release build ships as the per-user installer `Laneforge_<version>_x64-setup.exe`. It is not code-signed yet, so Microsoft Defender SmartScreen may show "Windows protected your PC". Select **More info**, then **Run anyway**. Uninstalling the app keeps `%USERPROFILE%\.laneforge`.

## How it works

```text
Laneforge desktop
  ├─ Tauri shell
  ├─ React interface
  └─ Local .NET host on 127.0.0.1
       ├─ Git branches and worktrees
       ├─ Claude Code and Codex processes
       ├─ Local agent session logs
       └─ Local SQLite state
```

The host binds to a random loopback port and protects every route with a per-launch bearer token. Source code, prompts, session data, and costs stay on your machine unless an agent tool sends them elsewhere. See [PRIVACY.md](PRIVACY.md) for the complete data and network behavior.

## Development

Start the full development app:

```bash
./scripts/dev.sh
```

On Windows, run `.\scripts\dev.ps1` in PowerShell.

Run the main checks:

```bash
dotnet build backend/Laneforge.slnx
dotnet test --solution backend/Laneforge.slnx
pnpm --dir desktop/ui test
pnpm --dir desktop/ui build
cargo check --manifest-path desktop/shell/Cargo.toml
```

Maintainer automation uses [RTK](https://github.com/rtk-ai/rtk) to compress command output for coding agents. Contributors can run every documented command directly; RTK is not required to develop, install, or run Laneforge.

See [CONTRIBUTING.md](CONTRIBUTING.md) for setup, browser tests, contribution rules, and the complete verification matrix.

## Contributing

Bug reports, feature proposals, documentation improvements, and code contributions are welcome. Start with the [contribution guide](CONTRIBUTING.md), then use the repository's [issue chooser](https://github.com/laneforge-dev/laneforge/issues/new/choose) or open a focused pull request.

## Laneforge repositories

| Repository | Purpose |
|---|---|
| **[`laneforge`](https://github.com/laneforge-dev/laneforge)** | Desktop app, local host, CLI, and agent integrations |
| [`laneforge-website`](https://github.com/laneforge-dev/laneforge-website) | Product website |
| [`laneforge-design`](https://github.com/laneforge-dev/laneforge-design) | Shared tokens, fonts, brand assets, and design checks |

## Repository layout

| Path | Contents |
|---|---|
| `backend/` | .NET 10 core, contracts, Native AOT host, CLI, source generators, and tests |
| `desktop/shell/` | Tauri 2 shell, window and tray integration, notifications, and sidecar lifecycle |
| `desktop/ui/` | React, TypeScript, Vite, Tailwind CSS, and shadcn/ui |
| `plugins/` | Claude Code and Codex integrations for externally started sessions |
| `docs/mockups/` | Standalone HTML design references used for UI development |
| `scripts/` | Development, sidecar, CLI, and packaging scripts |

## Security

Report vulnerabilities through GitHub private vulnerability reporting. See [SECURITY.md](SECURITY.md).

## License

Laneforge is licensed under [Apache-2.0](LICENSE).

Laneforge is an independent project. It is not affiliated with or endorsed by Anthropic or OpenAI. Claude, Claude Code, Codex, and OpenAI are trademarks of their respective owners.
