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
  <a href="#requirements"><img src="https://img.shields.io/badge/platform-macOS%2013%2B%20%7C%20Windows%2011%20x64-black.svg" alt="macOS 13 or later and Windows 11 x64"></a>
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

Laneforge is a local-only desktop app for running, monitoring, and controlling parallel AI coding agents. Each managed agent gets an isolated Git branch and worktree. Sessions started in terminals and other apps can be imported alongside them.

Early access supports macOS 13 and later on Apple Silicon and Intel Macs, and Windows 11 on x64.

## What Laneforge does

| Capability | What you get |
|---|---|
| Agent cockpit | One card per active lane across every registered repository: repository, lane, branch, status, latest messages, changed files and any pending approval, with a message box for the lane's agent. A card opens its lane. |
| Managed agents | Work always starts from a repository and gets its own lane: an `lf/<name>` branch and worktree. Create an empty lane with New lane… (⌘N), or type a prompt in a repository's "Start a lane…" box to create a lane and start Claude Code or Codex in it. Then prompt, interrupt, stop, or continue the session. No agent starts on the main checkout. |
| Observed agents | Import Claude Code and Codex sessions started in a terminal or another app with Import sessions… (repository tree, a repository's menu or ⌘K), then follow them through their local session logs. Each lands in its lane: the branch lane of its worktree or the read-only "main" lane. A folder that is not registered can be added first, and a folder without Git can be initialized with one commit. Settings → Agent defaults → Discover sessions automatically (off by default) imports new sessions in registered repositories on its own. Turn markers in the transcripts show when a session is Idle rather than still running. |
| Terminal sessions | With the Laneforge plugin connected, message a running terminal session from Laneforge: messages wait until the agent finishes its turn, survive a host restart, and can be cancelled until delivered. Continue in Laneforge, in the session or on its cockpit card, takes the session over so Laneforge runs it from then on. Settings → Plugins shows each plugin's status with Install plugin, Trust hooks (Codex) and Recheck, and a notice points there while a plugin needs attention. |
| Chat and attachments | Tool calls show as readable cards: commands, edits with highlighted diffs, reads, searches, web and MCP calls, tasks and to-dos. Attach screenshots and other files to a message with Attach files, drag and drop, or paste; Laneforge sends them natively where the agent supports it, else by path, and never writes them into the worktree. |
| Agent outputs | Images and files an agent returns, generates or shares appear in the timeline as thumbnails, generated-image cards and file chips (Open, Show in folder, Copy path). Outputs lists them all for a session with search, filters and a preview. |
| Usage limits | The Limits page shows the account-wide Claude Code and Codex limits: 5-hour, weekly and model windows, reset times, plan and credits, with "Limit reached" when one is used up. Compact meters next to Send open it, and `/usage` prints a summary in the chat. Limits are read without spending model tokens. |
| Repositories and lanes | Every piece of agent work is a lane in a registered Git repository. The Repositories page lists active lanes first, then each repository with its lanes; a lane opens its chat and its diff side by side behind a Chat \| Diff switch, with later runs shown as dividers in one chat. Sessions on the main checkout sit in a read-only "main" lane, and sessions outside registered repositories stay hidden. Add repository… (⌘⇧O) adds one repository, or offers Scan a folder… to list the Git repositories up to three levels inside a folder (skipping hidden folders, `node_modules` and linked worktrees) with their branch and last commit, and add the selected ones at once. The base branch is `main`, else `master`, else the remote's default branch, else the checked-out branch. |
| Archive and delete | Archive lane moves a lane's chats out of the tree until Show archived is on. Delete lane… removes its chats from Laneforge (history, attachments; their spend stays in Costs and budgets as "Deleted lanes"), the Claude Code and Codex transcripts on disk (Codex threads through Codex itself), and, with a checkbox on by default, its worktree and `lf/<name>` branch. Other agent files such as file history or shell snapshots go only if you tick them. The "main" lane offers Delete chat…, which never touches Git. A lane whose agent still works can be deleted when it finishes: it shows as deleting, survives a restart, and Cancel deletion keeps it. A repository's menu archives or deletes all its lanes after one confirmation and lists any that failed. Deleted sessions are never imported again. The Git dialog's "Delete the lane afterwards" uses the same deletion. |
| Lane Git | A lane's header shows how far it is ahead of or behind the base branch and `origin`, its uncommitted files and its pull request with checks and review. Update from base, Pull, Push, Create pull request or Merge locally, and Merge pull request (merge, squash or rebase) run the installed `git` with your own Git config and `gh`. A shared dialog commits uncommitted files first. Conflicts abort and list the files: ask the lane's agent to resolve them, or open them in your editor and finish or abort the merge from a banner. Conflicts never reach the main checkout. Without a GitHub remote or a signed-in `gh`, only the GitHub actions are off. Settings → Tools picks the editor: one Laneforge detects, or a custom command. |
| Radar | Each repository opens its Radar, which finds lanes changing the same files before their branches collide. Lanes without changes show "No changes yet". |
| Needs you | Handle approval requests, agent questions, unread finished responses and conflicts from one screen, grouped by lane ("lf/login waits for approval"). A response counts as read once you open its session or mark it read, and a desktop notification announces a finished response while Laneforge is in the background. |
| Cost tracking | Review token use and cost per repository, then per lane, with agent, model and outcome breakdowns. Runs on the main checkout count under the "main" lane; Optimization names the repository and lane of each finding. |
| Personalization | Choose light, dark, or automatic appearance plus separate themes, UI fonts, and code fonts. |

## See it

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/overview.png">
  <img src="docs/assets/overview-light.png" alt="Cockpit with one card per active lane across two repositories, a Needs you strip and a command approval on a Codex lane">
</picture>

### Catch conflicts early

Radar finds lanes that change the same files before their branches collide.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/conflict-radar.png">
  <img src="docs/assets/conflict-radar-light.png" alt="Radar with a high-risk overlap between two lanes, their shared files and a summary">
</picture>

### Answer every agent in one place

Needs you collects approvals and questions from all lanes.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/needs-you.png">
  <img src="docs/assets/needs-you-light.png" alt="Needs you card with a question from a Claude Code lane and two answer options">
</picture>

### Review each lane before it lands

Diff shows the changed files, files shared with other lanes, and the code side by side.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/diff.png">
  <img src="docs/assets/diff-light.png" alt="Diff tab of a lane with the changed-file tree and an inline diff">
</picture>

### See what agents produced

Outputs lists the images and files an agent generated, with a preview.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/outputs.png">
  <img src="docs/assets/outputs-light.png" alt="Outputs dialog with a generated image selected and its preview">
</picture>

### Track cost and outcomes

Break spend down by agent, model, repository, and lane.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/costs.png">
  <img src="docs/assets/costs-light.png" alt="Costs page with spend, budget pace, merged and abandoned lanes, and daily spend">
</picture>

### Make it yours

Choose light, dark, or automatic appearance, a theme, a UI font, and a code font. Theme families include Laneforge, Catppuccin, Nord, Gruvbox, Tokyo Night, Solarized, and Rosé Pine. UI choices include SF Pro, Inter, Geist, and JetBrains Mono. Code choices include JetBrains Mono, MesloLGS NF, Geist Mono, IBM Plex Mono, Iosevka, and Commit Mono.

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
| Claude Code | Claude agent execution |
| Codex | Codex agent execution and shared terminal sessions |

`./install.sh` on macOS and `.\install.ps1` on Windows check these tools and print the missing installation steps.

## Install

Laneforge currently builds from source.

### macOS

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

### Command-line tool

Start Claude Code with `laneforge-cli launch claude-code [args]` to hand an idle terminal session to Laneforge and bring it back with Enter.

| Command | Purpose |
|---|---|
| `radar` | Show overlapping changes between the branches of a repository |
| `agents`, `agents sessions` | List the supported agents and the known sessions |
| `launch <agent-id> [args]` | Start an agent so its session can move to Laneforge and back |
| `hooks install`, `hooks trust`, `hooks remove` `<agent-id>` | Manage the Laneforge plugin of an agent |
| `hook <agent-id> <hook-kind>`, `mcp <agent-id>` | Called by the plugins, not by you |

After updating from a version before 0.3.0 of the plugins, install the agent plugins again: run the installer, or `laneforge-cli hooks install <agent-id>`.

Codex shared terminal sessions use the official app-server daemon and fall back to a per-session app-server for managed work. If Laneforge reports a daemon warning, run `codex app-server daemon restart`, then check again.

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
```

The interface reads state over HTTP and receives live updates from the host as server-sent events. Attachments and images that agents return are stored once by content hash in a local blob store in the Laneforge data folder; unreferenced blobs are swept automatically. The host binds to a random loopback port and protects every route with a per-launch bearer token. Source code, prompts, session data, and costs stay on your machine unless an agent tool sends them elsewhere. See [PRIVACY.md](PRIVACY.md) for the complete data and network behavior.

## Development

Start the full development app:

```bash
./scripts/dev.sh
```

On Windows, run `.\scripts\dev.ps1` in PowerShell. Development data lives in `~/.laneforge-dev/data` and survives restarts; add `--clear` (Windows: `-Clear`) to start with an empty database.

Run the main checks:

```bash
dotnet build backend/Laneforge.slnx
dotnet test --solution backend/Laneforge.slnx
cargo check --manifest-path desktop/shell/Cargo.toml
cd desktop/ui
pnpm test
pnpm build
```

Run `pnpm` from `desktop/ui` with the latest pnpm. The install and dev scripts update it; by hand, run `scripts/update-pnpm.sh` (Windows: `scripts\update-pnpm.ps1`). For browser tests, also from `desktop/ui`: `pnpm test:e2e` runs the UI E2E tests (run `pnpm test:e2e:install` once first), and `pnpm test:e2e:real` runs the real host against fake agents (see [real E2E tests](docs/agents/e2e-real.md)).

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
