# Backend

Rules for `backend/` and `plugins/`. The root [AGENTS.md](../AGENTS.md) also applies.

## Projects

| Folder | Contents |
|---|---|
| `src/Laneforge.Common` | Shared technical building blocks |
| `src/Laneforge.Git` | Git, GitHub CLI and overlap detection |
| `src/Laneforge.Agents` | Claude Code and Codex integrations |
| `src/Laneforge.Contracts` | Transport records, event names, error and text codes |
| `src/Laneforge.App` | Use cases, persistence, jobs |
| `src/Laneforge.Server` | HTTP and SSE host, the `laneforge-host` sidecar |
| `src/Laneforge.Cli` | `laneforge-cli` |
| `src/Laneforge.CommandLine` | Basics shared by the CLI and the tools |
| `src/Laneforge.SourceGenerators` | Compile-time code generation |
| `tools/` | Migrations and benchmark reports |
| `tests/` | [Tests](../docs/agents/testing.md#backend), shared fakes, benchmarks |

## Commands

Run from `backend/`:

| Purpose | Command |
|---|---|
| Build | `rtk dotnet build Laneforge.slnx` |
| All tests | `rtk bypass dotnet test --solution Laneforge.slnx` |
| One test project | `rtk bypass dotnet test --project tests/<Project>` |
| Add a migration | `rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>` |
| Check migrations | `rtk dotnet run --project tools/Laneforge.Migrations -- check` |
| Native AOT sidecar | `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`) |
| Native AOT CLI | `rtk sh ../scripts/build-cli.sh` (Windows: `rtk pwsh -File ../scripts/build-cli.ps1`) |

## Where to read

| Task | File |
|---|---|
| Add a type, module, endpoint or job | [architecture](../docs/agents/backend/architecture.md) |
| Write C# | [conventions](../docs/agents/backend/conventions.md) |
| Queries, entities, migrations, events | [persistence](../docs/agents/backend/persistence.md) |
| Git or GitHub commands | [git](../docs/agents/backend/git.md) |
| Agent integrations, plugins, models | [agents](../docs/agents/backend/agents.md) |
| Running, observed and terminal sessions, hooks | [sessions](../docs/agents/backend/sessions.md) |
| Repositories, lanes, lane Git, overlap | [workspaces](../docs/agents/backend/workspaces.md) |
| Tasks, labels, issues | [tasks](../docs/agents/backend/tasks.md) |
| Prices, tokens, usage limits | [costs](../docs/agents/backend/costs.md) |
| User settings | [settings](../docs/agents/backend/settings.md) |
| Attachments, agent images and files | [media](../docs/agents/backend/media.md) |
| Security, startup, test mode, environment variables | [server](../docs/agents/backend/server.md) |
| CLI commands, MCP tools | [cli](../docs/agents/backend/cli.md) |
| Performance | [benchmarks](../docs/agents/benchmarks.md) |
