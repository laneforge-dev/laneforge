# Backend

Rules for `backend/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

Run from `backend/` so `global.json` selects the pinned SDK:

- Build: `rtk dotnet build Laneforge.slnx`
- Test: `rtk bypass dotnet test --solution Laneforge.slnx`
- Add migration: `rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>`
- Check migrations: `rtk dotnet run --project tools/Laneforge.Migrations -- check`
- Native AOT sidecar: `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`)
- Benchmarks: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --filter <pattern>`
- Git parser benchmarks: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --local --filter "*GitParserBenchmarks*" "*OverlapDetectorBenchmarks*"`; Git process counts: add `--git-process-counts` instead of the filter
- Agents benchmarks: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --local --filter "Laneforge.Benchmarks.Agents.*"`; results in `benchmarks/results/agents-*.md`
- Session benchmarks: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --local --filter "*AgentEventApplierBenchmarks*" "*ObservedIngestionBenchmarks*" "*App.HookBenchmarks*"`; results in `benchmarks/results/agent-event-applier.md`, `observed-ingestion.md`, `app-hooks.md`
- Agents tests only: `rtk bypass dotnet test --project tests/Laneforge.Agents.UnitTests` and `tests/Laneforge.Agents.IntegrationTests` (the integration tests drive `Laneforge.FakeAgents` through `FakeAgentExecutables`; Codex daemon tests use `FakeCodexDaemon` for the Unix-socket/WebSocket protocol)
- Workspace benchmarks: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --local --filter "*RadarRefresherBenchmarks*" "*RadarWatcherIgnoreBenchmarks*" "*DiscoverRepositoriesBenchmarks*"`; results in `benchmarks/results/radar-refresher.md`, `radar-watcher-ignore.md`, `discover-repositories.md`
- Local runs need Git 2.38 or newer on `PATH`.
- Git tests only: `rtk bypass dotnet test --project tests/Laneforge.Git.IntegrationTests` (needs Git 2.38 or newer on `PATH`)
- Metrics: `rtk dotnet-counters monitor -n Laneforge.Server --counters Laneforge.*` (use the legacy Host process name until the Server composition root replaces it)

Source projects:

- `Laneforge.Common`: shared building blocks with no feature dependencies.
- `Laneforge.Git`: Git and GitHub operations; references Common only.
- `Laneforge.Agents`: agent integrations; references Common only.
- `Laneforge.App`: application handlers and persistence; composes Contracts, Agents, Git and Common.
- `Laneforge.Server`: HTTP/SSE edge; references App, Contracts and Common.
- `Laneforge.Cli`: Native AOT CLI composition root.
- `Laneforge.Contracts`: transport contracts shared with clients.
- `Laneforge.SourceGenerators`: compile-time registration, mapping and command generation.
- `Laneforge.Core` and `Laneforge.Host`: legacy projects retained until the staged refactor completes.

App folders: `Abstraction/` (public and internal interfaces), `Persistence/` (connections, store, unit of work, operations journal, migrations, `Scripts/`), `Events/`, `Mediator/`, `Jobs/`, `Startup/`, `Live/`, `Metrics/`, and feature areas (`Workspaces/`, `Sessions/`, `Costs/`, `Attachments/`, `Media/`) with `Models/` and `Persistence/`. `Costs/` adds `Pricing/`, `Report/`, `Budgets/`, `Insights/`, `Yield/`, `UsageLimits/` and `Mapping/`. Server folders: `Security/`, `Sidecar/`, `Discovery/`, `Errors/`, `Events/`, `Health/`, `Endpoints/`.

Tests mirror modules in `Laneforge.Common.UnitTests`, `Laneforge.Git.IntegrationTests`, `Laneforge.Agents.UnitTests`, `Laneforge.Agents.IntegrationTests`, `Laneforge.App.UnitTests`, `Laneforge.App.IntegrationTests`, `Laneforge.Server.IntegrationTests` and `Laneforge.Cli.IntegrationTests`. Shared helpers belong in `Laneforge.Testing`; performance tests belong in `Laneforge.Benchmarks`.

Session tests in `Laneforge.App.IntegrationTests/Sessions/` build an `AppHarness` with a `FakeAgent` (`FakeAgent.Exclusive()` or `FakeAgent.Shared()`) through `SessionWorld`, script agent output with `FakeAgentScript`, drive hooks with `FakeAgentHooks.OnParse` and `ILiveApp.HookAsync`, and advance timeouts with `AdvanceUntilDoneAsync` on the harness `FakeTimeProvider`. After the hook route change, reinstall the agent plugins so their hooks call `laneforge-cli hook <agent-id> <hook-kind>`.

Agent protocol fixtures belong under `tests/Laneforge.Testing/Fixtures`; upstream schemas belong in a new versioned `.agent-schemas/<vendor>/<version>/` folder and existing versions are never overwritten.

Read [backend architecture and C# conventions](../docs/agents/backend.md) before adding a type to a module.
