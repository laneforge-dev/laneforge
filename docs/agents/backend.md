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
| Agents owns its enums; Contracts mirrors them; App maps them with `Mapper` | Agents cannot reference Contracts | Agents remains reusable |
| App maps only in one `internal static partial class Mapper` in `Mappers/`, one file per target type (`Mapper.<Target>.cs`, `Contract` suffix dropped); overloads by source type are all named `Map` (a second target from the same source gets a descriptive name such as `MapSummary`); extra inputs are parameters; enum conversions are generated: list the pair as `[EnumMap<TSource, TTarget>]` in `Mapper.Enums.cs` and the source generator writes the `Map` overload by member name (a missing member is error LFEM001 unless a fallback is given), never write an enum switch, `Enum.Parse` or `ToString()` conversion by hand; mappers are static, synchronous and dependency-free; composers that need services or async lookups stay services in their area (`SessionViews`, `SettingsViews`) and call `Mapper.Map`; Contracts holds no mappers | Review | One place to find every mapping |
| SSE events use dotted names; stored enum text uses lowercase kebab-case; data directory override is `LANEFORGE_DATA_DIR` | LFET005 and review | Stable wire and storage formats |
| App feature folders mirror Contracts; infrastructure lives in `Persistence/`, `Events/`, `Mediator/`, `Jobs/`, `Startup/` and `Live/` | Review | A use case is discoverable from its route |
| Only Laneforge.Git starts `git` or `gh`; every call names a `GitCommand` | Git runner is internal | Undo, finalize and metrics stay centralized |
| Logic that only reads a type's own data is a method or property of that type. Equality that holds everywhere is `IEquatable<T>`; equality by a special rule is a `<Name>Comparer : IEqualityComparer<T>` (`RadarSnapshotComparer`); natural order is `IComparable<T>`; a special order is a `<Name>Comparer : IComparer<T>`. Static classes are left for parsers, mappers and message builders, logic on types of another module, and steps over several objects (Git commands on `GitContext`). Store records stay plain data | Review | Logic is found where its data is, and comparisons use the .NET interfaces |
| One type per file (except the `Mapper` partials), no nested types, no tuples, no comments, file-scoped namespaces, namespaces match folders | Review | Code stays navigable and searchable |
| Across awaits use `Memory<T>`; use `Span<T>` only synchronously; pooled buffers use `IBufferPool` with `using`; hot paths avoid LINQ, use `SearchValues`, and limit stackalloc to 1 KB | Counting-pool tests and benchmarks | Enforce the allocation budget |
| A static class never reads ambient state (environment variables, user folders, current time, current directory); it takes the value as a parameter, or becomes a service using `IUserEnvironment` or `TimeProvider` | Review and the grep check of #90 | Tests never touch the real user home |
| Each module owns one internal static `<Module>Metrics` meter and measures only at central points | Review | Metrics remain coherent |
| Each module owns its test projects; shared helpers live only in `Laneforge.Testing`; prefer real Git, SQLite and FakeAgents; fake only at `IGit` and `IAgent` seams | Project layout | Tests exercise stable interfaces |

Central package versions live in `Directory.Packages.props`. Managed worktrees live under `~/.laneforge/worktrees`; local state lives in `~/.laneforge/laneforge.db`. Development scripts use a throwaway database.

## Common building blocks

Use `Laneforge.Common` for shared technical infrastructure:

- `IProcessRunner`, `IRunningProcess`, `IProcessControl` and `IProcessInfo` instead of `Process.Start` or module-owned process helpers.
- `IRuntimeCaches` for single-flight caches, `IRuntimeLocks` for keyed locks and `IRuntimeFactory` for pending waiters. Every cache and lock is named by its key type: a cache key implements `ICacheKey<TValue>` and holds the name, lifetime and limits in `Options`; a lock key implements `ILockKey`. Keys live in `Laneforge.App/Runtime/CacheKeys` and `Runtime/LockKeys`, in `Laneforge.Git/Runtime` and next to `CodexDaemon`. One purpose is one key type; never reuse a key for a second cache or lock. Use `PathKey` (`IPathRules.Key`) for paths. Do not maintain `SemaphoreSlim` dictionaries, cache locks or `TaskCompletionSource` registries in feature modules.
- `ILaneforgeDirectories` and `IPathRules` instead of constructing `~/.laneforge` paths or comparing paths directly.
- `IExecutableLocator` for configured paths, `PATH`, known locations and cached fresh-path discovery.
- `IUserEnvironment` for environment variables, the home folder and well-known user folders. Tests replace it with `TestUserEnvironment`.
- `ISettings<T>` for user-changeable JSON groups and `AtomicFile` for standalone durable files.
- `IBufferPool` instead of using `ArrayPool<T>` directly. Dispose every rented buffer and every line yielded by `IRunningProcess.ReadLinesAsync`. Keep `Written` across an `await`; use `WrittenSpan` only in synchronous code.

These central implementations provide single-flight creation, waiter cleanup, process-tree ownership, executable miss caching and consistent platform paths.

## Errors

Module exceptions derive from `LaneforgeException`. Choose the closest `LaneforgeErrorKind`: `Invalid`, `NotFound`, `Conflict`, `Unavailable` or `Failed`. Keep stable strings in the module's public `<Module>ErrorCodes` class and mirror client-visible values in Contracts `ErrorCodes`.

The message is an English fallback. Every variable part of it also goes into `Values` (`ErrorValues`), and the server writes them as `values` next to `errorCode`, so a client can build the text in its own language. One code with several causes carries a `reason` from an `[EnumText]` enum. `detail` inside `Values` holds only original text of another program, such as stderr. `ErrorValuesTests` checks every exception.

Texts that are not errors follow the same rule. A module returns `DisplayText` (code, English fallback text, values), keeps its codes in `<Module>TextCodes`, and Contracts mirrors all of them in `TextCodes`; `TextCodesTests` checks the mirror. The API sends `DisplayTextContract`. Validators add `ValidationTexts` entries; the problem response keeps `errors` (text per field) and adds `fieldErrors` with field, code, text and values. Cost insights use their `kind` as the code. A missing title or model is `null`, never an English placeholder. The database stores codes, enum texts and user content, never text in a UI language.

## Git module

- Entry point is `IGit`: `InspectAsync` (git found, version, minimum 2.38 for `merge-tree --write-tree`), `LocateAsync` (main worktree and base branch, fallback `origin/HEAD` → `main` → `master` → current branch), `In(path)` (a lightweight `IGitRepository` handle with the groups `Worktree`, `Branch`, `Stash` and `Remote`), `BeginTransaction(IGitJournal)`, `UndoAsync` and `FinalizeAsync`. GitHub goes through `IGitHub` (`Auth`, `Pr`); lane overlaps through `IConflictRadar`.
- Only Laneforge.Git starts `git` or `gh`. Every call names a `GitCommand` or `GhCommand` member; its `[GitCommand(words, GitUndo, GitFinalize)]` / `[GhCommand(words, GitUndo)]` attribute drives the generated `GitCommandInfo`, `GitCommandText` (stored text) and the undo/finalize handler bases.
- Transaction rule: inside a transaction a `Supported` command records an undo entry through `IGitJournal.RecordAsync` before it runs; `GitFinalize.Required` records a finalize entry after it; `NotPossible` throws `GitCommandNotTransactionalException`; `NotNeeded` just runs. `IGitTransaction` has no commit or rollback: App's unit of work calls `IGit.UndoAsync` / `IGit.FinalizeAsync` with the journaled entries. Both are idempotent; blocked steps throw `GitUndoBlockedException` / `GitFinalizeBlockedException` and stay for recovery.
- Locking: App holds its per-repository lock from prepare until its unit of work commits; Git locks only per command and per undo or finalize step.
- Git failures surface as typed exceptions with `GitErrorCodes` (for example `GitBranchExistsException`, `GitPushRejectedException`, `GitMergeBlockedException`). Callers never parse stderr.
- Internal folders: `Options/` (technical options under `Laneforge:Git:Commands`), `Process/` (`GitProcess`, environment, error classification, readiness), `Parsing/` (span parsers), `Repositories/` (`IGit` and `IGitRepository` implementations), `Transactions/` (journal payloads, staging, undo, finalize), `GitHub/` (`gh` client), `Overlaps/` (radar reading and overlap detection), `Metrics/`.
- Only `Process/GitProcess` starts `git` and only `GitHub/GitHubProcess` starts `gh`; `GitReadinessCheck` (`git --version` before a path is known) is the one exception. Every Git call runs with raw output (`ProcessRequest.RawOutput`) so NUL-separated output stays intact.
- `GitContext.RunAsync` applies the central rule for every invocation: undo entry before a `Supported` command, finalize entry after a `GitFinalize.Required` one, `GitCommandNotTransactionalException` for `NotPossible`, accepted exit codes, lock-contention retries, error classification and the duration metric. `Covered` contexts (for example `add` + `commit` inside `Init`) skip the journal but still refuse `NotPossible`.
- Parsing: parsers implement `IGitParser<TResult>` (`Abstraction/Parsing`), are singletons resolved through `IGitParserFactory`, and run through `GitContext.ReadAsync<TParser, TResult>`, which always returns the output buffer to the pool and turns unexpected output into `GitCommandException`. Parsers read `ReadOnlySpan<byte>`, use no LINQ, and allocate strings only for returned fields. `DiffParser` also streams line by line through `GitDiffReader`.
- Two-phase lane creation: PREPARE creates `refs/laneforge/pending/<operation>/<branch>` and a detached worktree locked with reason `laneforge:<operation>` in `<common git dir>/laneforge/staging/<operation>/` (or a sibling `.laneforge-staging` folder when a move across volumes would fail). FINALIZE publishes the branch in one `update-ref --stdin` transaction, switches the worktree to it, unlocks it and moves it to its final path. Recovery undoes the undo entries in reverse (presumed abort) or replays the finalize entries; every step checks preconditions and is idempotent.
- `Switch`, `WorktreeMove`, `WorktreeUnlock` and `Reset` are `NotPossible` inside a transaction: they only run inside finalize or undo steps, which run outside the rule. `Push`, `BranchDelete`, `WorktreeRemove` and `Rebase` are `NotPossible` because they cannot be undone.
- Git-only operations stay atomic through a `merge-tree --write-tree` preflight: merge and pull change nothing when the preflight reports conflicts, and a merge that still stops is aborted.
- Metrics (`Laneforge.Git` meter): `laneforge.git.command.duration` (ms, tags `command`, `outcome`), `laneforge.git.command.lock_retries`, `laneforge.git.undo.steps` and `laneforge.git.finalize.steps` (tags `command`, `outcome`).

## Agents module

- `IAgentFactory` lists the registered agents and resolves one by `AgentId` (unknown ids throw `AgentNotFoundException`). Code outside an agent's own folder takes ids only from data.
- `IAgent` is pure composition of ten required parts: `Installation` (readiness: executable, version, sign-in, hooks; only `NotReady` blocks), `Sessions` (start, resume, fork `IAgentSession`), `ObservedSessions`, `LiveSessions`, `UsageLimits`, `Launcher`, `Hooks`, `Attachments` and `Transcripts`. Differences between agents live in the implementation and in `AgentDescriptor` flags (`LiveMode`, `CanForkActiveSession`, `HasUsageLimits`), never in checks for an agent name.
- Agent output is the `AgentEvent` record hierarchy. Add an event with one file and one `[JsonDerivedType]` line on `AgentEvent`; `AgentEventKinds` and `AgentEventJsonContext` pick it up.
- Hooks are stateless: `IAgentHooks` describes, parses and formats only; waiting and decisions happen in App. Unused kinds throw `AgentHookUnsupportedException`, invalid payloads `AgentHookPayloadException`.
- Agents holds no settings state. App passes user values as `AgentSettings` on every call.
- Each agent folder follows one layout: `<Agent>Agent`, `<Agent>Options` (+ validator), `<Agent>Paths`, and feature folders (`Sessions/`, `Parsing/`, `Observed/`, `Hooks/`, `Installation/`, `LiveSessions/`, `Launcher/`, `UsageLimits/`, `Attachments/`, `Transcripts/`, `Protocol/`). A session is `<Agent>Session` plus a mutable `<Agent>SessionState`; event parsers are static and take `ReadOnlySpan<byte>`, the state and a reusable `List<AgentEvent>`.
- Hot paths stay pooled: process and socket lines arrive as `IPooledBuffer<byte>`, Codex messages are peeked with `CodexEnvelope.Read` and unknown methods are dropped before any allocation, observed logs are read in pooled 64 KiB chunks by `ObservedLogFiles` with the parser state carried in the cursor. Tests guard rentals with `CountingBufferPool`.
- Codex connects through the app-server daemon (Unix socket, WebSocket upgrade) when `Laneforge:Agents:Codex:UseDaemon` is on and `codex app-server daemon version` reports a usable daemon, and falls back to a stdio `codex app-server` otherwise; `CodexConnector` owns that choice.
- Readiness checks executable, minimum version, sign-in and hooks in order. Only `NotReady` blocks work; `Warning` and `CheckFailed` remain usable. A missing, outdated, signed-out or hook-restricted Codex daemon produces one warning and disables shared live sessions while managed sessions use stdio fallback.

Observed logs: the parser reports `ObservedTurn` (`Open`, `Completed`, `Aborted`). `Completed` and `Aborted` make the session idle, only `Completed` marks a response as ready. A response of an imported session that already stopped counts as read. One log is read and applied by one caller at a time under `ObservedSourceLock`. The lock order is import, source, session write; code that holds the session write lock never starts an ingest.

## Adding an agent

1. Create one folder under `Laneforge.Agents` (beside `Claude/` and `Codex/`) and never reference another agent's folder.
2. Add `<Agent>Agent : IAgent` with `[SingletonService(typeof(IAgent))]` and a `public static AgentId Id`.
3. Implement all ten parts; express capability differences through the descriptor flags.
4. Keep upstream schemas and fixtures under `.agent-schemas/<vendor>/<version>/`.

## Test fakes

App tests use `FakeGit` (with `FakeGitJournal` and `FakeGitHub`) and `FakeAgent` / `FakeAgentFactory` / `FakeAgentSession` from `Laneforge.Testing` instead of mocks. `FakeGit` applies the same transaction rule as the real module; `AgentEvents` builds common events.

Agents integration tests use the executable personas in `Laneforge.FakeAgents`. `FakeCodexDaemon` hosts the real Unix-socket/WebSocket boundary in process, shares thread state across clients and records daemon requests, turns and CLI queue fallbacks.

## Options vs settings

Options are fixed technical configuration bound at startup under `Laneforge:<Module>:<Area>` and validated on start. Settings are user-changeable values stored in named `ISettings<T>` JSON groups. Do not use options for values changed by the UI or settings for deployment/runtime tuning.

## Existing implementations

- Before planning a ported feature, inspect the paused prototype in `../../server/backend` and state intentional deviations.

## CLI

- `CliApp.RunAsync` picks one of three start paths: `hook` (`HookStart`, only Agents, Common and the live connection), `launch` and the ConsoleAppFramework commands. Keep the `hook` path free of App, Git and SQLite registrations; it runs on every agent event.
- `RemoteLiveApp` implements `ILiveApp` over HTTP. `LiveHostConnection` reads the discovery file once and again only after a failed call.
- Exit codes follow the error kind (`CliExitCodes`): 1 failed, 2 invalid, 3 unavailable, 64 usage. `hook` uses 2 only for a woken wait, because agents read it as blocking.
- Commands that read the database need the current schema; the CLI never migrates.
- Tests run commands in process through `CliHarness`. Only `ClaudeTerminalTests` start the real process, because they need a console.

## Diagnostics

`GET /api/diagnostics/metrics` (UI token) returns every `Laneforge.*` measurement since start. From outside, use `dotnet-counters monitor -n Laneforge.Server --counters Laneforge.*`.

## C# conventions

- One top-level type per file; nested types are not allowed.
- Each project has one root `Abstraction/` directory. Group interfaces by feature and match namespaces to folders.
- Interfaces declare instance members only: no `static abstract` or `static virtual` members. A type-level value such as cache options goes behind an instance property that returns the type's static field.
- App use cases use Mediator with Query/Command, Handler and Validator under `<Area>/<UseCase>/`; Server maps the route in `Endpoints/<Area>/` and only sends the message.
- Use pipeline behaviours, `IEndpoint` and exceptions with `errorCode`.
- Register services with `[SingletonService]`, `[ScopedService]`, `[TransientService]` or `[RegisterImplementations]`; do not add manual registrations.
- Register options in the module with `AddOptions<T>().BindConfiguration(T.Section).ValidateOnStart()`. Validate with DataAnnotations and an `[OptionsValidator]` partial validator.
- Stored enums require `[EnumText]` and `[Text]` on every member. Store entities require `[StoreTable]` plus generated keys, indexes and foreign keys; never add hand-written mappings.
- Declare Git operations with `[GitCommand(words, GitUndo, GitFinalize)]`.
- Prefer these generated, compile-time-checked APIs for Native AOT safety and to catch invalid declarations during builds.
- Empty lists are `[]`, never `null`. Prefer collection expressions over `.ToList()`.
- Every options section name is `nameof(T)`.
- API contract changes must update matching UI TypeScript types.

## App persistence

- Read through the scoped `ILaneforgeStore` (read-only; `Add`/`Update`/`Remove` throw). Write through `IUnitOfWorkFactory.Begin()`: changes queue in order and apply in one `BEGIN IMMEDIATE` transaction on `CommitAsync`. Disposing without commit discards everything. Commit once per handler or batch.
- Start every user-facing query with `Active()` (hides lanes that are not `ready`, and repositories and sessions with `deleted_at`). Put queries in `<Area>/Persistence/<Area>Queries.cs`; entities are `<Name>Record` in `<Area>/Models/`.
- Store failures surface as `StoreException`: UNIQUE → `Conflict` (`Store.Conflict`), FK → `Invalid` (`Store.InvalidReference`), BUSY → `Unavailable` (`Store.Busy`).
- Server never touches the store.
- Every pooled connection sets `synchronous = NORMAL`, `cache_size`, `temp_store = MEMORY`, `mmap_size` and `journal_size_limit` from `StoreOptions` (`Laneforge:App:Store`: `CacheSizeKibibytes`, `MmapSizeBytes`, `JournalSizeLimitBytes`, `BusyTimeout`, `MaxIdleConnections`). `StoreOptimizeJob` runs `PRAGMA optimize` after startup and every `OptimizeInterval` (6 h).
- The caller owns the event sequence: compute it once per batch with `NextEventSequenceAsync` and pass it to the event, cost and media rows; the store never renumbers. A duplicate `(session_id, sequence)` is a bug and fails the commit with `Store.Conflict`.
- A list that grows with use is paged: keyset on an index that covers the order (`(updated_at, id)` for sessions), `take` capped, `next` as an opaque cursor; never load every row to show the first page. A query that matches ids against a list batches the ids (500 per query).
- Rows that only grow are pruned by a job in batches with one commit per batch (`PruneResolvedPendingInputsJob`, `Laneforge:App:Sessions:PendingInputs`: `KeepResolved` 30 days, `BatchSize` 500).

## Operations journal

- Git steps inside a unit of work go through `work.Git` (an `IGitTransaction`). The first undo entry inserts an `operations` row (`preparing`) and every undo entry is written durably before the git step runs; finalize entries are buffered.
- `CommitAsync` writes the store changes and marks the operation `committed` with its finalize steps in the same transaction, then runs the finalize steps and deletes the operation. A failed store commit undoes the git steps in reverse order.
- Undo and finalize steps that fail stay in `operation_steps` with `attempts` and `last_error`. `OperationRecovery` runs at startup and as a job: `preparing` → undo, `committed` → finalize; operations of a running unit of work are skipped.

## Migrations

Change the entity mapping attributes, then run from `backend/`:

```bash
rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>
```

The tool writes `src/Laneforge.App/Persistence/Scripts/<yyyyMMddHHmmss>_<Name>.sql` (embedded into App). Review the generated SQL, edit renames and data updates by hand, never edit a script that has shipped, and commit the script with the EF migration files. `MigrationRunner` applies scripts in file order at startup, each in one transaction with foreign keys off and a `pragma_foreign_key_check` before commit, and records them in `schema_history`. A database with tables but no `schema_history` is a pre-migration database and is discarded. The CLI never migrates; it calls `EnsureCurrent` and fails with `Store.SchemaPending` or `Store.SchemaUnknown`. CI fails when the entity model has pending changes (`-- check`).

## Events

- `IEvent` + `IEventHandler<T>` only for real in-process consequences; `work.Events.Add(...)` queues them, and they are dispatched after a successful commit. Handler failures are logged and counted, never rolled back.
- `IClientEvent` records go to the UI over SSE via `work.Events.Publish(...)` (after commit) or `IClientEventPublisher`. `ICoalescingClientEvent` keeps one entry per `Type` and `CoalescingKey` per unit of work at its first position. Every client event type must be registered in `ContractsJsonContext` and named in `ClientEventTypes`.
- `ClientEventStream` serializes once to UTF-8, skips serialization without subscribers, replays from `Last-Event-ID` within its ring, and sends `resync` when a client falls behind or the gap is gone.

## Jobs and validation

- Background work is a `PeriodicJob<TService>` registered with `AddJob<TJob, TService>()`; it waits for the startup gate, runs on start, every `Interval`, and early on `JobTrigger<TService>.Request()` (coalesced). Each run gets its own scope.
- Validators implement `IValidator<TMessage>` (synchronous, `ref ValidationErrors`); `ValidationBehaviour` collects every failure and throws one `ValidationException` (`Validation.Failed`, field errors in `errors`).

## Sessions and live sessions

- `Sessions/` holds the session use cases (one folder per slice), the run loop (`Runtime/`), event application (`Events/`), pending inputs, observed ingestion and import (`Observed/`), share, cleanup and recovery. `Live/` holds the terminal side: hooks, live channels, the queued message store and the terminal handoff.
- One live run per lane: `LiveSessions` holds the lane lock lease for the life of the run; a second start on the lane fails with `Lane.Busy`.
- A session's lane is bound once, at start or import, and never changes.
- One event writer per session: every write to a session's events or row takes `SessionWriteLock`; lifecycle changes (start, send, stop, take-over) take `SessionLifecycleLock` first.
- Agent events are applied only through `AgentEventApplier` inside a unit of work; client events are published through the unit of work, never before commit.
- Hooks reach App only through `ILiveApp` and the generic route `/api/hooks/{agentId}/{hookKind}`; the launcher reports to `/api/live/{agentId}/launcher`. App code never checks an agent name.
- Exclusive agents (one process owns the session) take queued messages through `wait`/`stop` hooks; Shared agents get them through `IAgentLiveSessions.DeliverAsync`.
- Queued terminal messages change only through `LiveMessageQueue` with an `IUnitOfWork`, so they survive a restart.
- Hook pending inputs register their waiter before the input becomes visible, so an answer is never lost.

## Workspaces

- `Workspaces/` holds `Repositories/`, `Lanes/` (with `Files/`, `Publishing/`, `Merged/`, `Deletions/`), `LaneGit/`, `Radar/` and `Editors/`, one folder per slice.
- Lanes are rows with Guid ids. Every repository has one Main lane (its own checkout); Branch lanes live in their own worktree under `ILaneforgeDirectories.Worktrees`.
- Git and store changes go together only through `IUnitOfWork`; git-only writes (commit, discard, pull, push, merge) run under `RepositoryWriteLock` for the repository.
- The radar refreshes only through `RadarSignals`: `Bump(laneId)` marks a lane dirty, `Request(repositoryId)` asks for a refresh. `RadarRefresher` reads only lanes whose `(laneId, head, mergeBase, dirtyStamp)` changed and publishes `radar.updated` only when `RadarSnapshotEquality` sees a change.
- `LaneCleanup` is the only path that removes a lane; a lane deletion is decided once (`Waiting` → `Deleting`) and then only finished forward by `LaneDeletionProcessor`.
- A `Publishing` lane is only finished forward by `LanePublisher`, never rolled back by a handler.
- Handlers do not catch git errors; only the radar job boundary turns `GitCommandException` into a snapshot error.

## Costs

- `Costs/` holds `Models/`, `Persistence/`, `Pricing/`, `Report/`, `Budgets/`, `Insights/` (with `Rules/`), `Yield/` and `UsageLimits/`, one folder per slice.
- Costs are captured at write time: `AgentEventApplier` prices each `UsageReported` once through `AgentEventPricer` and writes one `cost_records` row in the same unit of work. Reports never re-price.
- Reports aggregate in SQL through `IStoreSqlReader` (`CostReportSql`); tool activity comes from `json_extract` as slim `CostActivity` rows, cached per `(session, last sequence)`. Lane yield is cached per git state and read with at most three lanes in parallel.
- Budgets go only through `IBudgetGuard`: every entry point that starts or feeds an agent calls `EnsureNewWorkAllowed`; spend is recorded after commit; each budget has its own `AtLimit` (`warn`, `block`, `stop`).
- Usage limits change only through `UsageLimitsState` and `UsageLimitsRefresher` (job + `JobTrigger`); pushes from agents are coalesced per agent and persisted by the next run.
- User-changeable values live in `ISettings<T>` groups; `budgets` is owned by Costs.

## Settings, attachments and media

- User-changeable values live only in `ISettings<T>` groups: one JSON file per group under `ILaneforgeDirectories.Settings`, one record per group in `<Area>/Models/`, and the owning area registers its group (`AddSettingsGroup`). App owns `general` and `agents`; Costs owns `budgets`.
- Agents never read settings: callers pass `AgentSettings` from `IAgentSettingsProvider.For(agentId)`.
- The preferred agent comes only from `PreferredAgentResolver`: a stored known agent wins; otherwise the first agent with usable readiness, with the `missingPreferredAgent` hint. An unknown preferred agent is rejected on save.
- Reactions to settings changes live in `SettingsChangeReactions` (one `settings.changed` per changed group, carrying only the group name) and in the agent catalog's readiness refresher. `IAgentAvailability.GetAsync` caches readiness per agent and `AgentSettings` for five minutes. Every use case that starts agent work calls `IAgentAvailability.EnsureReadyAsync` first; only `NotReady` blocks it. `AgentCatalog/` serves `/api/agent-catalog` from the same cache and publishes `agent.availability-changed` after every recheck.
- All paths come from `ILaneforgeDirectories`: blobs under `Blobs`, attachments under `Attachments`.
- Attachments change only through `AttachmentStore`, media only through `SessionMediaRegistry`. Both write rows in the caller's unit of work; blob puts happen before the commit. Files on disk are removed after a failed commit by the caller (`RemoveFolders`) or later by the sweep (`AttachmentSweepJob`: staged uploads older than 24 h, folders of missing or deleted sessions, unreferenced blobs older than 1 h).
- File copies and hashing use `IBufferPool` buffers; `Memory<byte>` crosses `await`, `Span<byte>` stays synchronous.
- Media content is served with `X-Content-Type-Options: nosniff` and a sandboxed CSP; open and reveal go through `IFileLauncher` (macOS `open`, Windows `explorer.exe`).

## Server rules

- Every endpoint calls `RequireClient(ClientKind)`: `Cli` for hooks, launcher and live commands; `Ui | Cli` for reads both use; `Ui` otherwise. Startup throws when an endpoint has none.
- Map errors by `LaneforgeErrorKind`, never by status in modules; `LaneforgeExceptionHandler` writes problem details with `errorCode`. No logic in endpoints: route → App → result. Add an area with one `app.Map<Area>Endpoints()` line in `EndpointMapping`.

## AOT constraints

- `Laneforge.Server` and `Laneforge.Cli` must publish with Native AOT without trim/AOT warnings.
- Use source-generated `System.Text.Json`; avoid reflection and EF Core.
- Console logs go to stderr because the first stdout line is the sidecar `{"port":n}` handshake.

## Performance

Every benchmark result says what it was before, what it is now, which change made the difference, and whether the number is good enough.

- **Pipeline:** `rtk sh scripts/benchmark.sh run <Class>` (Windows: `rtk pwsh -File scripts/benchmark.ps1 run <Class>`) checks out `bench/baseline` into a temporary worktree, runs the baseline side, then the current side (`backend/tests/Laneforge.Benchmarks`), with the same fixtures, and writes `backend/benchmarks/results/<name>.md`. `fixtures [--seed n]` only generates inputs; `report <Class>` rewrites the result file from the newest artifacts. The tool lives in `backend/tools/Laneforge.BenchmarkReport`.
- **Baseline:** the tag `pre-69` marks the branch point of the #69 stack. The branch `bench/baseline` (from `pre-69`, never merged) holds `Laneforge.Benchmarks.Baseline`, one adapter class per scenario against the code before #69. A new scenario with an old counterpart needs an adapter there with the same class, method and parameter names.
- **Fixtures:** generated deterministically (default seed 69) into the git-ignored `backend/benchmarks/fixtures/`, read by both sides through `LANEFORGE_BENCH_FIXTURES`. No real logs in the repository.
- **Scenario metadata:** every current-side class carries `[Scenario(title, code, issue, branch, input)]`; a new class or method carries `[NewInIssue(n)]`. Counts (git spawns, commits, client events) go through `BenchmarkCounters` into `counters.tsv` and appear as extra columns.

Rules:

1. **The function existed before:** before/after is required. Before is the real old code on `pre-69`, never a legacy re-implementation inside the new code and never the new code configured to act like the old one.
2. **The old code has no callable unit** (logic inside an old endpoint or background service): measure at the common boundary, the same input from outside on both sides (in-process HTTP to the real server, the same log file to import, the same folder to discover), plus counts as extra columns.
3. **The function is new:** current state only, `Before: none, new in #<issue>`, no change columns.
4. **Every result has a target** in `backend/benchmarks/targets.md` (confirmed by the user, chosen as in [Choosing a target](#choosing-a-target)). The indicator compares the after or current median with it: 🟢 under 50%, 🟡 50–100%, 🔴 over the target. A 🔴 result is documented in its result file with the cause and a possible fix; a follow-up issue is opened only when decided, not automatically. Change columns: ✅ faster or smaller by more than 5%, ➖ within 5%, ❌ slower or larger by more than 5%.
5. **Name every change by issue and commit title**, never by a hash. Branch names and the tag `pre-69` are allowed.
6. **Script measurements:** whole-process numbers (sidecar start to port and RSS, hook command start, stderr lines with one running agent) come from `scripts/measure-sidecar.*`, `scripts/measure-cli-hook.*` and `scripts/measure-sidecar-log.sh` on the published Native AOT binaries and land in the same result format through `benchmark.sh script-report`.
7. **Measurement conditions:** `MediumRun`, the reference machine (Apple M5, macOS), CPU idle check before each side (abort above 20% load), both sides one after the other in one script run.
8. **When to benchmark:** a hot path (per event, per line, per request), something the user waits for, something that grows with data, or a claimed improvement. Rare work on small data that nobody waits for gets no benchmark; a claimed count improvement there is asserted in a test.

### Choosing a target

A target says what is good enough for the user, on the fixture's input size. It is never derived from the current measurement. Pick the rule that fits the scenario, round to a plain number and write the reason in user terms in the `Reason` column:

1. **The user sees the result:** use perception thresholds. 16 ms (one frame) for streamed output and UI updates; 100 ms for something that should feel instant (filtering, a warm page); 1 s for something that should keep the user in flow (a dialog filling, the radar after a change); a few seconds for an explicit action the user started (an import).
2. **Something blocks on the answer:** an agent hook or another process waiting for the app gets a budget that adds no noticeable delay to its own step (low milliseconds).
3. **Hot path:** work that runs per event, per line or per request must be negligible next to what surrounds it (the event, a git process of several milliseconds, an HTTP request). This gives budgets in microseconds.
4. **Throughput:** a stream reader or parser must stay far ahead of its producer; state the rate (for example 200 MB/s for process output) and turn it into a time for the fixture.
5. **Grows with data:** fix the size in the input (10,000 lines, 20 MB, 30 lanes, 50,000 usage rows) and apply rule 1 or 2 to that size.

A scenario with several cases of different weight gets one row per case (`Burst64`, `64`, `ColdCache`); otherwise one `*` row. Change a confirmed target only with the user's agreement, and say why in the commit.

Result file templates (generated; `Verdict`, the `Ref` column, `What changed` and `Trade-offs`/`Follow-up` are written by hand and kept on every re-run):

- **Before/after:** title, `**Verdict:**`, `**Indicator:**` for the worst case, a table with scenario, input, code (`pre-69` and the current branch and issue) and machine, then per case before, after, change, allocations before/after, target share, indicator and ref, extra count columns, `## What changed` (ref, change, issue, commit title) and `**Trade-offs:**`.
- **Current only:** the same header with `| Before | none, new in #<issue> |`, per case median, allocations, target share, indicator and ref, `## What changed` and `**Follow-up:**`.

## Skills

- Test runs: `dotnet-test:run-tests`
- Test authoring: `dotnet-test:code-testing`
- Refactors: `dotnet:csharp-refactoring`
- Build failures: matching `dotnet-msbuild:*` skill
- Radar performance: `dotnet-diag:analyzing-dotnet-performance`
