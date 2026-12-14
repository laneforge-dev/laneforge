# Backend Architecture and C# Conventions

## Module rules

The durable decision is recorded in [ADR 0006](../adr/0006-backend-module-architecture.md).

| Rule | How enforced | Why |
|---|---|---|
| Server → App, Contracts, Common; App → Contracts, Agents, Git, Common; CLI → App, Agents, Git, Common, Contracts; Agents and Git → Common only | Project references | Dependencies point down; Agents and Git remain reusable and independent |
| Public surface is interfaces in root `Abstraction/`, data types in `Models/` and exceptions in `Exceptions/`; everything else is `internal` | Visibility and IVT only to a module's own tests | Internals can change without touching callers |
| Each module exposes one public `Add<Module>()`; generated `AddLaneforge<Module>Services()` stays internal; modules never register other modules | Generated class visibility and review | Composition roots decide what runs |
| Services use registration attributes; options use `BindConfiguration` and `[OptionsValidator]`; user-changeable values use `ISettings<T>` | Generator diagnostics and review | Native AOT safety and one place per value kind |
| Agents has one folder per agent (`Claude/`, `Codex/`) and shared code in `Agents/Common/`; agent folders never use each other; outside code never names an agent | Review and data-driven `AgentId` | Adding an agent stays localized |
| App handlers compose; App services and state modules do not depend on each other | Review | Avoid hidden call chains |
| Server contains endpoints only: route → `mediator.Send` → result; no mapping, persistence, Git or Agents access | Server lacks Git and Agents references | HTTP remains a thin edge |
| Module exceptions derive from `LaneforgeException` with `LaneforgeErrorKind`; `HttpStatusCode` exists only in Server | Common base type | Server maps error kinds once |
| Error codes use `Area.Name`; Git and Agents own their constants; Contracts mirrors their strings | Review and contract comparison tests | Modules and UI share one spelling |
| Agents owns its enums; Contracts mirrors them; App maps by name with Mapperly | Agents cannot reference Contracts | Agents remains reusable |
| SSE events use dotted names; stored enum text uses lowercase kebab-case; data directory override is `LANEFORGE_DATA_DIR` | LFET005 and review | Stable wire and storage formats |
| App feature folders mirror Contracts; infrastructure lives in `Persistence/`, `Events/`, `Mediator/`, `Jobs/`, `Startup/` and `Live/` | Review | A use case is discoverable from its route |
| Only Laneforge.Git starts `git` or `gh`; every call names a `GitCommand` | Git runner is internal | Undo, finalize and metrics stay centralized |
| One type per file, no nested types, no tuples, no comments, file-scoped namespaces, namespaces match folders | Review | Code stays navigable and searchable |
| Across awaits use `Memory<T>`; use `Span<T>` only synchronously; pooled buffers use `IBufferPool` with `using`; hot paths avoid LINQ, use `SearchValues`, and limit stackalloc to 1 KB | Counting-pool tests and benchmarks | Enforce the allocation budget |
| Each module owns one internal static `<Module>Metrics` meter and measures only at central points | Review | Metrics remain coherent |
| Each module owns its test projects; shared helpers live only in `Laneforge.Testing`; prefer real Git, SQLite and FakeAgents; fake only at `IGit` and `IAgent` seams | Project layout | Tests exercise stable interfaces |

Central package versions live in `Directory.Packages.props`. Managed worktrees live under `~/.laneforge/worktrees`; local state lives in `~/.laneforge/laneforge.db`. Development scripts use a throwaway database.

## Common building blocks

Use `Laneforge.Common` for shared technical infrastructure:

- `IProcessRunner`, `IRunningProcess`, `IProcessControl` and `IProcessInfo` instead of `Process.Start` or module-owned process helpers.
- `IRuntimeFactory` for keyed locks, single-flight caches and pending waiters. Do not maintain `SemaphoreSlim` dictionaries, cache locks or `TaskCompletionSource` registries in feature modules.
- `ILaneforgeDirectories` and `IPathRules` instead of constructing `~/.laneforge` paths or comparing paths directly.
- `IExecutableLocator` for configured paths, `PATH`, known locations and cached fresh-path discovery.
- `ISettings<T>` for user-changeable JSON groups and `AtomicFile` for standalone durable files.
- `IBufferPool` instead of using `ArrayPool<T>` directly. Dispose every rented buffer and every line yielded by `IRunningProcess.ReadLinesAsync`. Keep `Written` across an `await`; use `WrittenSpan` only in synchronous code.

These central implementations provide single-flight creation, waiter cleanup, process-tree ownership, executable miss caching and consistent platform paths.

## Errors

Module exceptions derive from `LaneforgeException`. Choose the closest `LaneforgeErrorKind`: `Invalid`, `NotFound`, `Conflict`, `Unavailable` or `Failed`. Keep stable strings in the module's public `<Module>ErrorCodes` class and mirror client-visible values in Contracts `ErrorCodes`.

## Git module

- Entry point is `IGit`: `InspectAsync` (git found, version, minimum 2.38 for `merge-tree --write-tree`), `LocateAsync` (main worktree and base branch, fallback `origin/HEAD` → `main` → `master` → current branch), `In(path)` (a lightweight `IGitRepository` handle with the groups `Worktree`, `Branch`, `Stash` and `Remote`), `BeginTransaction(IGitJournal)`, `UndoAsync` and `FinalizeAsync`. GitHub goes through `IGitHub` (`Auth`, `Pr`); lane overlaps through `IConflictRadar`.
- Only Laneforge.Git starts `git` or `gh`. Every call names a `GitCommand` or `GhCommand` member; its `[GitCommand(words, GitUndo, GitFinalize)]` / `[GhCommand(words, GitUndo)]` attribute drives the generated `GitCommandInfo`, `GitCommandText` (stored text) and the undo/finalize handler bases.
- Transaction rule: inside a transaction a `Supported` command records an undo entry through `IGitJournal.RecordAsync` before it runs; `GitFinalize.Required` records a finalize entry after it; `NotPossible` throws `GitCommandNotTransactionalException`; `NotNeeded` just runs. `IGitTransaction` has no commit or rollback: App's unit of work calls `IGit.UndoAsync` / `IGit.FinalizeAsync` with the journaled entries. Both are idempotent; blocked steps throw `GitUndoBlockedException` / `GitFinalizeBlockedException` and stay for recovery.
- Locking: App holds its per-repository lock from prepare until its unit of work commits; Git locks only per command and per undo or finalize step.
- Git failures surface as typed exceptions with `GitErrorCodes` (for example `GitBranchExistsException`, `GitPushRejectedException`, `GitMergeBlockedException`). Callers never parse stderr.

## Agents module

- `IAgentFactory` lists the registered agents and resolves one by `AgentId` (unknown ids throw `AgentNotFoundException`). Code outside an agent's own folder takes ids only from data.
- `IAgent` is pure composition of ten required parts: `Installation` (readiness: executable, version, sign-in, hooks; only `NotReady` blocks), `Sessions` (start, resume, fork `IAgentSession`), `ObservedSessions`, `LiveSessions`, `UsageLimits`, `Launcher`, `Hooks`, `Attachments` and `Transcripts`. Differences between agents live in the implementation and in `AgentDescriptor` flags (`LiveMode`, `CanForkActiveSession`, `HasUsageLimits`), never in checks for an agent name.
- Agent output is the `AgentEvent` record hierarchy. Add an event with one file and one `[JsonDerivedType]` line on `AgentEvent`; `AgentEventKinds` and `AgentEventJsonContext` pick it up.
- Hooks are stateless: `IAgentHooks` describes, parses and formats only; waiting and decisions happen in App. Unused kinds throw `AgentHookUnsupportedException`, invalid payloads `AgentHookPayloadException`.
- Agents holds no settings state. App passes user values as `AgentSettings` on every call.

## Adding an agent

1. Create one folder under `Laneforge.Agents` (beside `Claude/` and `Codex/`) and never reference another agent's folder.
2. Add `<Agent>Agent : IAgent` with `[SingletonService(typeof(IAgent))]` and a `public static AgentId Id`.
3. Implement all ten parts; express capability differences through the descriptor flags.
4. Keep upstream schemas and fixtures under `.agent-schemas/<vendor>/<version>/`.

## Test fakes

App tests use `FakeGit` (with `FakeGitJournal` and `FakeGitHub`) and `FakeAgent` / `FakeAgentFactory` / `FakeAgentSession` from `Laneforge.Testing` instead of mocks. `FakeGit` applies the same transaction rule as the real module; `AgentEvents` builds common events.

## Options vs settings

Options are fixed technical configuration bound at startup under `Laneforge:<Module>:<Area>` and validated on start. Settings are user-changeable values stored in named `ISettings<T>` JSON groups. Do not use options for values changed by the UI or settings for deployment/runtime tuning.

## Existing implementations

- Before planning a ported feature, inspect the paused prototype in `../../server/backend` and state intentional deviations.
- `Laneforge.Host` follows applicable patterns in `~/Desktop/Programming/Chatly/src/Chatly.WebApi`, subject to the AOT constraints below.

## C# conventions

- One top-level type per file; nested types are not allowed.
- Each project has one root `Abstraction/` directory. Group interfaces by feature and match namespaces to folders.
- Host use cases use Mediator with Query/Command, Handler, Validator and Endpoint under `Features/<Feature>/Endpoints/<UseCase>/`.
- Use pipeline behaviours, `IEndpoint` and exceptions with `errorCode`.
- Register services with `[SingletonService]`, `[ScopedService]`, `[TransientService]` or `[RegisterImplementations]`; do not add manual registrations.
- Register options in the module with `AddOptions<T>().BindConfiguration(T.Section).ValidateOnStart()`. Validate with DataAnnotations and an `[OptionsValidator]` partial validator.
- Stored enums require `[EnumText]` and `[Text]` on every member. Store entities require `[StoreTable]` plus generated keys, indexes and foreign keys; never add hand-written mappings.
- Declare Git operations with `[GitCommand(words, GitUndo, GitFinalize)]`.
- Prefer these generated, compile-time-checked APIs for Native AOT safety and to catch invalid declarations during builds.
- Empty lists are `[]`, never `null`. Prefer collection expressions over `.ToList()`.
- Every options section name is `nameof(T)`.
- API contract changes must update matching UI TypeScript types.

## Schema changes

Change the entity mapping attributes, then run:

```bash
rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>
```

Review the generated SQL. Edit renames and data updates by hand, then commit both the migration and script. CI fails when the entity model has pending changes.

## AOT constraints

- `Laneforge.Host` and `Laneforge.Cli` must publish with Native AOT without trim/AOT warnings.
- Use source-generated `System.Text.Json`; avoid reflection and EF Core.
- Console logs go to stderr because the first stdout line is the sidecar `{"port":n}` handshake.

## Skills

- Test runs: `dotnet-test:run-tests`
- Test authoring: `dotnet-test:code-testing`
- Refactors: `dotnet:csharp-refactoring`
- Build failures: matching `dotnet-msbuild:*` skill
- Radar performance: `dotnet-diag:analyzing-dotnet-performance`
