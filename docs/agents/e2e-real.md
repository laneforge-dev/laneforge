# Real end-to-end tests

`desktop/ui/e2e-real/` drives the real UI against a real `Laneforge.Host`, with no mocked API. The mocked suite in `desktop/ui/e2e/` stays as is.

Run it:

- `cd desktop/ui && rtk pnpm test:e2e:real` builds the host (Debug) once, then runs the suite.
- `LANEFORGE_E2E_SKIP_BUILD=1` skips the host build.
- `LANEFORGE_E2E_KEEP=1` keeps the temporary sandbox and prints its path.
- Run `cd desktop/ui && rtk pnpm test:e2e:install` once first.

## Harness

Each Playwright worker gets its own sandbox (`support/laneforgeEnvironment.ts`):

- A temporary `HOME`, so `~/.laneforge` (SQLite DB, worktrees), `~/.claude/projects` and `~/.codex` are isolated.
- A Git repository `demo-app`, with a bare `origin` remote that `main` is pushed to.
- `Laneforge.Host` is started with `dotnet <dll>`, a random token and a minimal `PATH`. The port comes from the stdout handshake.
- Vite is started with `VITE_HOST_PORT` and `VITE_HOST_TOKEN`. Its origin is added through `SidecarOptions__AllowedOrigins__0`.

Agents are deterministic fakes in `e2e-real/fixtures/bin/`. They speak the same protocols as the backend fakes in `backend/tests/Shared/Fixtures`:

- `claude` speaks stream-json over stdio and reacts to the first word of the prompt:
  - `EDIT <file> <text>` appends to the file and commits.
  - `ASK <command>` requests approval to run a Bash command.
  - `VERIFY` runs `pnpm test` three times, with output over 4 KB each.
  - Any other prompt gets a plain streamed reply.
- `codex` speaks the app-server JSON-RPC and supports `EDIT` too.
- `gh` answers `--version`, `auth status` and `pr create`, and logs each call to the file in `LANEFORGE_E2E_GH_LOG`.

## Scenario

`dev-flow.spec.ts` is one serial dev flow:

1. Settings: register a repository and set the agent paths.
2. Start a Claude lane; chat with it.
3. Allow an approval in Needs you.
4. Start a parallel Codex lane that edits the same file; check the Radar overlap and the diff.
5. Costs and Optimization: Apply an opportunity.
6. Create a PR against the bare remote.
7. End the session and resume it.
8. Check an observed terminal session is view-only.
9. A finished terminal response shows in Needs you until it is opened.
10. Check theme and fonts persist across a reload.
11. Archive the sessions and remove the lanes.

Assertions cover the UI plus real side effects: Git branches, worktrees and the remote, the `gh` call log, and SQLite rows (read with `node:sqlite`).

Laneforge has no "delete lane" feature, so the test removes worktrees and branches with Git after archiving.

