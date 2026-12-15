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
- A Git repository `demo-app` whose `origin` is `https://github.com/laneforge-e2e/demo-app.git`, rewritten by `url.<bare remote>.insteadOf` to a local bare repository that `main` is pushed to. Laneforge therefore sees a GitHub remote while every push stays local.
- `Laneforge.Host` is started with `dotnet <dll>`, a random token and a minimal `PATH`. The port comes from the stdout handshake.
- Vite is started with `VITE_HOST_PORT` and `VITE_HOST_TOKEN`. Its origin is added through `SidecarOptions__AllowedOrigins__0`.

Agents are deterministic fakes in `e2e-real/fixtures/bin/`. They speak the same protocols as the backend fakes in `backend/tests/Laneforge.Testing/Fixtures`:

- `claude` speaks stream-json over stdio and reacts to the first word of the prompt:
  - `EDIT <file> <text>` appends to the file and commits.
  - `ASK <command>` requests approval to run a Bash command.
  - `VERIFY` runs `pnpm test` three times, with output over 4 KB each.
  - Any other prompt gets a plain streamed reply.
- `codex` speaks the app-server JSON-RPC and supports `EDIT` too.
- `gh` answers `--version`, `auth status`, `pr create` and the pull request `api graphql` query (no pull request until `pr create` ran), and logs each call to the file in `LANEFORGE_E2E_GH_LOG`.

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
13. Archive the sessions, then delete both lanes with their worktrees and branches, and delete the imported chat of the "main" lane.

Assertions cover the UI plus real side effects: Git branches, worktrees and the remote, the `gh` call log, and SQLite rows (read with `node:sqlite`).

Deleting runs against the sandbox only: the host gets `ObservedSessionsOptions__ClaudeHomePath` and `ObservedSessionsOptions__CodexHomePath` under the sandbox home, so no real transcript is touched. The test checks the worktrees, branches, transcript file, `agent_sessions` and `deleted_sessions` rows afterwards.

Lane ids are Guids. Real E2E scripts read them from the lane list or the `Location` header of a created lane; they never build them from names.
