# Real end-to-end tests

`desktop/ui/e2e-real/` drives the real UI against a real `Laneforge.Server`, with no mocked API. The mocked suite in `desktop/ui/e2e/` stays as is.

Run it:

- `cd desktop/ui && rtk pnpm test:e2e:real` builds `Laneforge.Server` (Debug) once, then runs the suite.
- `LANEFORGE_E2E_SKIP_BUILD=1` skips the server build.
- `LANEFORGE_E2E_KEEP=1` keeps the temporary sandbox and prints its path.
- Run `cd desktop/ui && rtk pnpm test:e2e:install` once first.

## Harness

Each Playwright worker gets its own sandbox (`support/laneforgeEnvironment.ts`):

- A temporary `HOME` (and `USERPROFILE` on Windows), so `~/.claude/projects` and `~/.codex` are isolated. `LANEFORGE_DATA_DIR` points at `<home>/.laneforge` (SQLite DB, worktrees, `settings/*.json`).
- `settings/agents.json` is seeded with agent paths that don't exist, so the server never falls back to a real `claude` or `codex` on the machine; the Settings step sets the fake paths.
- A Git repository `demo-app` whose `origin` is `https://github.com/laneforge-e2e/demo-app.git`, rewritten by `url.<bare remote>.insteadOf` to a local bare repository that `main` is pushed to. Laneforge therefore sees a GitHub remote while every push stays local.
- `Laneforge.Server` is started with `dotnet <dll>`, a random `LANEFORGE_TOKEN` and a minimal `PATH`. The port comes from the stdout handshake. Short intervals come from `Laneforge__App__*` keys (observed scan, lane deletion, radar); `Laneforge__Agents__Codex__UseDaemon=false` keeps Codex on stdio.
- Vite is started with `VITE_HOST_PORT` and `VITE_HOST_TOKEN`. Its origin is added through `Laneforge__Server__Sidecar__AllowedOrigins__0`.

Agents are deterministic fakes in `e2e-real/fixtures/bin/`. They speak the same protocols as the backend fakes in `backend/tests/Laneforge.Testing/Fixtures`:

- `claude` speaks stream-json over stdio and reacts to the first word of the prompt:
  - `EDIT <file> <text>` appends to the file and commits.
  - `ASK <command>` requests approval to run a Bash command.
  - `VERIFY` runs `pnpm test` three times, with output over 4 KB each.
  - Any other prompt gets a plain streamed reply.
- `claude` also answers `auth status --json` and the `plugin` commands.
- `codex` (0.178.0) speaks the app-server JSON-RPC (`thread/start`, `thread/resume`, `thread/fork`, `turn/start`, `config/batchWrite`) and supports `EDIT` too; `plugin` and `queue` calls exit 0.
- `gh` answers `--version`, `auth status`, `pr create`, `pr view`, `pr list` and `pr merge` (no pull request until `pr create` ran), and logs each call to the file in `LANEFORGE_E2E_GH_LOG`.

Hooks of the fake agents post to the generic route `/api/hooks/{agentId}/{hookKind}` (for example `/api/hooks/claude-code/stop`) and the launcher reports to `/api/live/{agentId}/launcher`, both with the CLI token from the **Discovery file**.

Backend agent integration tests additionally use `Laneforge.Testing.Agents.FakeCodexDaemon`. It hosts the daemon's Unix socket and WebSocket JSON-RPC boundary, shares threads across clients, and covers daemon selection, stdio fallback, attach, delivery, unsubscribe and queue behavior without a real Codex installation.

## Scenario

`dev-flow.spec.ts` is one serial dev flow:

1. Settings: register a repository and set the agent paths.
2. Scan the sandbox folder: the registered repository shows as added, an empty one can't be selected, `node_modules` is skipped, and nothing is added.
3. Start a Claude lane; chat with it.
4. Allow an approval in Needs you, under its lane.
5. Start a parallel Codex lane that edits the same file; check the Radar overlap and the diff.
6. Costs lists the lane; Optimization: Apply an opportunity.
7. Create a pull request from the lane Git panel against the remote; the header then shows it.
8. Commit an uncommitted file from the Git dialog and merge the Codex lane locally into `main`.
9. End the session and resume it.
10. Check a terminal session stays hidden until it is imported through Import sessions…, then lands view-only in the "main" lane.
11. A finished terminal response shows in Needs you under the "main" lane until it is opened.
12. Check theme and fonts persist across a reload.
13. Archive the sessions, then delete the lanes with their worktrees and branches. The "main" lane offers no delete; its transcripts stay.

Assertions cover the UI plus real side effects: Git branches, worktrees and the remote, the `gh` call log, and SQLite rows (read with `node:sqlite`).

Deleting runs against the sandbox only: the server finds `~/.claude` and `~/.codex` through the sandbox `HOME`, so no real transcript is touched. The test checks the worktrees, branches, transcript files and `agent_sessions` rows afterwards.

Lane ids are Guids. Real E2E scripts read them from the lane list or the `Location` header of a created lane; they never build them from names.
