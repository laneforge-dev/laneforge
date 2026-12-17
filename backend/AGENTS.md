# Backend

Rules for `backend/`. Root [`AGENTS.md`](../AGENTS.md) also applies.

Run from `backend/` so `global.json` selects the pinned SDK:

- Build: `rtk dotnet build Laneforge.slnx`
- Test: `rtk bypass dotnet test --solution Laneforge.slnx`
- Add migration: `rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>`
- Check migrations: `rtk dotnet run --project tools/Laneforge.Migrations -- check`
- Native AOT sidecar: `rtk sh ../scripts/build-sidecar.sh` (Windows: `rtk pwsh -File ../scripts/build-sidecar.ps1`)
- Benchmarks (pre-69 baseline vs. current, writes `benchmarks/results/<name>.md`): `rtk sh ../scripts/benchmark.sh run <Class>` (Windows: `rtk pwsh -File ../scripts/benchmark.ps1 run <Class>`); fixtures only: `... fixtures`; report from existing artifacts: `... report <Class>`. Rules, templates and targets: [Performance](../docs/agents/backend.md#performance)
- Script measurements (sidecar start and memory, hook start, sidecar log volume): `scripts/measure-sidecar.*`, `scripts/measure-cli-hook.*` and `scripts/measure-sidecar-log.sh` (macOS only); run them on the reference Mac only
- Git process counts: `rtk dotnet run -c Release --project tests/Laneforge.Benchmarks -- --git-process-counts`
- Agents tests only: `rtk bypass dotnet test --project tests/Laneforge.Agents.UnitTests` and `tests/Laneforge.Agents.IntegrationTests` (the integration tests drive `Laneforge.FakeAgents` through `FakeAgentExecutables`; Codex daemon tests use `FakeCodexDaemon` for the Unix-socket/WebSocket protocol)
- Local runs need Git 2.38 or newer on `PATH`.
- Git tests only: `rtk bypass dotnet test --project tests/Laneforge.Git.IntegrationTests` (needs Git 2.38 or newer on `PATH`)
- Metrics: `rtk dotnet-counters monitor -n Laneforge.Server --counters Laneforge.*`; inside the app `GET /api/diagnostics/metrics` returns the same meters

Source projects:

- `Laneforge.Common`: shared building blocks with no feature dependencies.
- `Laneforge.Git`: Git and GitHub operations; references Common only.
- `Laneforge.Agents`: agent integrations; references Common only.
- `Laneforge.App`: application handlers and persistence; composes Contracts, Agents, Git and Common.
- `Laneforge.Server`: HTTP/SSE edge, published as the `laneforge-host` sidecar; references App, Contracts and Common.
- `Laneforge.Cli`: Native AOT CLI composition root.
- `Laneforge.Contracts`: transport contracts shared with clients.
- `Laneforge.SourceGenerators`: compile-time registration, mapping and command generation.

App folders: `Abstraction/` (public and internal interfaces), `Persistence/` (connections, store, unit of work, operations journal, migrations, `Scripts/`), `Events/`, `Mediator/`, `Jobs/`, `Startup/`, `Live/`, `Metrics/`, `Runtime/` (`CacheKeys/` and `LockKeys/`, one key type per cache and lock), `Mappers/` (the partial `Mapper` class, one `Mapper.<Target>.cs` per target type), and feature areas (`AgentCatalog/`, `Workspaces/`, `Sessions/`, `Costs/`, `Settings/`, `Attachments/`, `Blobs/`, `Media/`) with `Models/` and `Persistence/`. `Settings/` holds the `general` and `agents` group records in `Models/` plus `Get/` and `Update/`; `Attachments/` adds `Upload/`, `DeleteStaged/`, `Get/` and `Sweep/`; `Blobs/` holds the content-addressed `FileSystemBlobStore` and `BlobSweeper`; `Media/` adds `Launching/`, `List/`, `Content/`, `Open/` and `Reveal/`. `Costs/` adds `Pricing/`, `Report/`, `Budgets/`, `Insights/`, `Yield/` and `UsageLimits/`. Server folders: `Security/`, `Sidecar/`, `Discovery/`, `Errors/`, `Events/`, `Health/`, `Diagnostics/`, `Endpoints/`. CLI folders: `Commands/<Command>/`, `Live/` (HTTP client of the running app), `Output/`, `Errors/`.

Tests mirror modules in `Laneforge.Common.UnitTests`, `Laneforge.Git.IntegrationTests`, `Laneforge.Agents.UnitTests`, `Laneforge.Agents.IntegrationTests`, `Laneforge.App.UnitTests`, `Laneforge.App.IntegrationTests`, `Laneforge.Server.IntegrationTests` and `Laneforge.Cli.IntegrationTests`. Shared helpers belong in `Laneforge.Testing`; performance tests belong in `Laneforge.Benchmarks`.

Session tests in `Laneforge.App.IntegrationTests/Sessions/` build an `AppHarness` with a `FakeAgent` (`FakeAgent.Exclusive()` or `FakeAgent.Shared()`) through `SessionWorld`, script agent output with `FakeAgentScript`, drive hooks with `FakeAgentHooks.OnParse` and `ILiveApp.HookAsync`, and advance timeouts with `AdvanceUntilDoneAsync` on the harness `FakeTimeProvider`. After the hook route change, reinstall the agent plugins so their hooks call `laneforge-cli hook <agent-id> <hook-kind>`.

Agent protocol fixtures belong under `tests/Laneforge.Testing/Fixtures`; upstream schemas belong in a new versioned `.agent-schemas/<vendor>/<version>/` folder and existing versions are never overwritten.

Read [backend architecture and C# conventions](../docs/agents/backend.md) before adding a type to a module.
