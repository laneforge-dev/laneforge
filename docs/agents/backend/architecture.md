# Backend architecture

## Purpose

The backend is the local host behind the desktop app and the CLI that agent plugins call. It is split into modules so that Git and the agent integrations stay reusable and the compiler enforces the direction of dependencies.

## Modules

```mermaid
graph TD
  Server --> App
  Server --> Agents
  Server --> Git
  Server --> Contracts
  Server --> Common
  Cli --> CommandLine
  Cli --> App
  Cli --> Agents
  Cli --> Git
  Cli --> Contracts
  Cli --> Common
  App --> Agents
  App --> Git
  App --> Contracts
  App --> Common
  Agents --> Common
  Git --> Common
  CommandLine --> Common
```

| Module | Responsibility |
|---|---|
| `Common` | Technical building blocks without feature knowledge: processes, caches, locks, paths, settings files, errors |
| `Git` | Everything that starts `git` or `gh`, and overlap detection. See [git](git.md) |
| `Agents` | One integration per agent behind `IAgent`. See [agents](agents.md) |
| `Contracts` | Transport records, client events, error and text codes. No behavior and no reference to another module |
| `App` | Use cases, persistence, jobs and the state of the running app |
| `Server` | HTTP and SSE edge and composition root, published as the `laneforge-host` sidecar. See [server](server.md) |
| `Cli` | `laneforge-cli`, the second composition root. See [cli](cli.md) |
| `CommandLine` | Command-line basics shared by the CLI and `backend/tools/` |
| `SourceGenerators` | Analyzer used by every source project. See [conventions](conventions.md#generated-code) |

The tools in `backend/tools/` are `Laneforge.Migrations` (references App and CommandLine) and `Laneforge.BenchmarkReport` (references CommandLine). They follow the structure of the CLI.

## Rules

- **Only composition roots register modules.** Each module exposes one public `Add<Module>()`. Modules never call the registration of another module, so Server and CLI decide what runs. That is why Server references Git and Agents.
- **Git and Agents know nothing above Common.** Agents therefore owns its own enums, Contracts mirrors them, and App maps between both.
- **Server has no logic.** Endpoints send a message to App and return the result. Exceptions: hook and launcher routes call `ILiveApp`, and health, diagnostics, the event stream and the test reset use their own service. Server never touches the store, Git or an agent to answer a request.
- **App composes.** Handlers combine services. Services and state objects of different areas do not call each other in chains, because a hidden chain makes locks and commits unpredictable.
- **Workspaces does not know Tasks.** It raises in-process events and other areas react. See [persistence](persistence.md#events).
- **Public means interface, model or exception.** Interfaces live in the root `Abstraction/`, data types in `Models/`, exceptions in `Exceptions/`. Everything else is `internal`.
- `InternalsVisibleTo` exists only for tests, `Laneforge.Testing`, `Laneforge.Benchmarks`, and from App to `Laneforge.Migrations`, which reads the entity model.

## Inside App

An area folder mirrors the area in Contracts and holds one folder per use case: a `<Name>Query` or `<Name>Command`, its handler and, if needed, its validator. Areas: `AgentCatalog`, `Attachments`, `Blobs`, `Costs`, `Live`, `Media`, `Sessions`, `Settings`, `Tasks`, `Workspaces`.

Infrastructure folders: `Persistence`, `Events`, `Mediator`, `Jobs`, `Startup`, `Resets`, `Runtime` (cache and lock keys), `Mappers`, `Metrics`.

```mermaid
graph LR
  Client[UI or CLI] --> Endpoint --> Mediator --> Validation --> Handler
  Handler --> Store[(SQLite)]
  Handler --> GitModule[Git]
  Handler --> Agent[Agents]
  Handler -->|commit| Events[Client events] -->|SSE| UI
```

## Startup

`IAppStartup` runs these steps in order. Jobs wait at the startup gate until all are done:

1. Apply migrations and ensure the installation row.
2. Recover interrupted [operations](persistence.md#operations-journal).
3. Run `IStartupRecovery` of stage `Sessions`, then of stage `Workspaces`.
4. Every `IAppStateLoader` fills in-memory state from the database.

Implementing `IStartupRecovery` or `IAppStateLoader` is enough to be registered.

## Background work

- A periodic job is a `PeriodicJob<TService>` registered with `AddJob<TJob, TService>()` in `AddApp`. It runs at start unless `RunOnStart` is false, then every `Interval`, and early on `JobTrigger<TService>.Request()`. Each run has its own scope.
- Register a singleton whose state a test reset must clear with `AddResettable<T>()`. Forgetting this makes [real E2E tests](../e2e.md#real-suite) depend on their order.

## Extending

**New endpoint with UI types**

1. Contracts: add request and response records under the area and register them in `ContractsJsonContext`.
2. App: add the message, handler and validator under `<Area>/<UseCase>/`. Add mappings in `Mappers/`.
3. Server: add the route in `Endpoints/<Area>/` with `RequireClient` and `ProducesStandardErrors`. A new area also needs one `Map<Area>Endpoints()` line in `EndpointMapping`.
4. UI: add the type in `desktop/ui/src/api/types/` and the method in `apiClient.ts`.
5. Also affected: error codes with texts in `locales/en/`, tests in App and Server, the fake host in `desktop/ui/src/test/fakeHost.ts`, and mocked E2E specs that answer the route.

Other checklists: [agent](agents.md#adding-an-agent), [setting](settings.md#adding-a-setting), [entity and migration](persistence.md#changing-the-schema), [client event](persistence.md#adding-a-client-event), [CLI command or MCP tool](cli.md#extending).
