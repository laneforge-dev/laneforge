# Privacy

Laneforge is a local desktop application. It has no Laneforge account, telemetry, analytics, advertising, or hosted synchronization service.

## Data stored locally

Laneforge stores registered repositories, agent sessions, events, settings, and cost summaries in `~/.laneforge/laneforge.db`. Managed worktrees live under `~/.laneforge/worktrees`. Installed Claude Code and Codex integration files live under `~/.laneforge/plugins`.

Prompts and agent output can contain source code, file paths, commands, and other sensitive project information. Anyone with access to the operating system user account and these files may be able to read them.

## Network access

The desktop UI talks only to a token-protected host bound to the local loopback interface. Laneforge invokes the locally installed Claude Code, Codex, Git, and GitHub CLI tools when requested; those tools follow their own configuration and privacy policies and may contact their providers.

Installing from source downloads build dependencies from their package registries. Creating a pull request uses the authenticated GitHub CLI.

## Removal

`./install.sh --uninstall` removes the app and launchers. Local data is retained by default. Use `./install.sh --uninstall --delete-data` to request deletion; the installer refuses unattended deletion when managed worktrees contain uncommitted changes.

Laneforge does not modify or delete the source repositories themselves during uninstall.
