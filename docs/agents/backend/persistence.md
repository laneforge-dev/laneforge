# Persistence and events

## Purpose

App owns one SQLite database, `laneforge.db` in the data folder. A change that touches the database, Git and the UI takes effect completely or not at all, also when the app crashes in between.

## Structure

- **Read** through the scoped `ILaneforgeStore`. It is read-only.
- **Write** through `IUnitOfWorkFactory.Begin()`. Changes queue in order and apply in one transaction on `CommitAsync`. Disposing without commit discards them.
- **Entities** are `<Name>Record` in `<Area>/Models/`, queries are in `<Area>/Persistence/`. There is no repository layer.
- Server never uses the store. The CLI reads it but never migrates.

```mermaid
sequenceDiagram
  participant H as Handler
  participant W as Unit of work
  participant G as Git
  participant D as SQLite
  H->>W: git step
  W->>D: write undo entry
  W->>G: run step
  H->>W: queue rows and events
  H->>W: CommitAsync
  W->>D: rows + finalize entries, one transaction
  W->>G: finalize
  W-->>H: publish events
```

## Rules

- Commit once per handler or batch.
- Start every user-facing query with `Active()`. It hides soft-deleted rows, lanes that are not ready and archived tasks. Archived lanes and sessions stay visible.
- Page every list that grows with use, except the active tasks, which the board needs at once: a keyset on an index that covers the order, a capped `take` and an opaque `next` cursor. Batch a query that matches ids against a list.
- Prune rows nobody needs any more in a job, in batches with one commit each. Session events, cost records and retired task prefixes stay.
- The caller owns the event sequence of a session: compute it once per batch with `NextEventSequenceAsync` and pass it to the event, cost and media rows. A duplicate is a bug and fails the commit.
- Store failures surface as `StoreException`: unique violation is `Conflict`, foreign key is `Invalid`, busy is `Unavailable`.

## Mapping attributes

- Properties are plain `{ get; set; }`. `Id` is the key; `[StoreKey(Order = n)]` marks another or a composite key.
- `[StoreForeignKey]` and `[StoreIndex]` go on the property. A composite index sits on its leading column with `With = [...]`. The generator rejects an index that is a prefix of another one and warns about a foreign key without an index.
- Filters and `[StoreCheck]` name columns as `{Property}` and enum members as `{Enum.Member}`.
- Stored enums need `[EnumText]`. Timestamps are UTC.
- Raw SQL uses the generated `<Entity>Table.Name` and `<Entity>Columns.<Property>` constants.

## Operations journal

An operation is the journal of a unit of work that ran Git steps.

- Git steps go through `work.Git`. The undo entry is durable before the step runs. Finalize entries are saved in the same transaction as the rows.
- A failed commit undoes the Git steps in reverse order.
- `OperationRecovery` runs at startup and as a job: a `preparing` operation is undone, a `committed` one is finished. It skips operations of a running unit of work. A step that fails stays in the journal and is tried again.
- Which Git commands may run inside a unit of work is defined in [git](git.md#transactions).

## Changing the schema

1. Change the entity and its attributes.
2. Run `rtk dotnet run --project tools/Laneforge.Migrations -- add <Name>` from `backend/`.
3. Review the script in `src/Laneforge.App/Persistence/Scripts/`. Write renames and data updates by hand.
4. Commit the script together with the EF migration files. `-- check` fails in CI when the model has pending changes.

Never edit a script that has shipped. The host applies new scripts at startup, each in its own transaction with a foreign key check, and records them in `schema_history`. The CLI fails with `Store.SchemaPending` until the app was started. A database newer than the program fails with `Store.SchemaUnknown`. A database from before the current baseline is discarded.

Also affected: queries and `Active()`, `Mapper`, contracts and UI types, and `desktop/ui/e2e-real/support/rows.ts`.

## Events

| Kind | For | How |
|---|---|---|
| `IEvent` with `IEventHandler<T>` | A consequence in another area of the same process | `work.Events.Add(...)` |
| `IClientEvent` | The UI | `work.Events.Publish(...)`, or `IClientEventPublisher` outside a unit of work |

- Events of a unit of work are sent only after a successful commit. A failing handler is logged and never rolls back the commit.
- `ICoalescingClientEvent` keeps one event per type and key within a unit of work. Use it when only the latest state matters.
- `LaneMerged` is raised wherever `MergedAt` is set, and only when the lane becomes merged. `PullRequestOpened` follows a pull request Laneforge creates.
- `ClientEventStream` replays missed events from `Last-Event-ID`. When the gap is no longer in its buffer, it sends `resync` and the UI reloads.
- After each burst the stream sends one comment line. WebKit can hold back the last chunk of a `fetch` stream, and the UI would show that event only with the next heartbeat.

### Adding a client event

1. Add the record in `Contracts/Events` and its dotted name in `ClientEventTypes`.
2. Register it in `ContractsJsonContext`.
3. Publish it through the unit of work.
4. UI: add the name to `ServerEventTypes` and its payload type, then handle it as described in [desktop architecture](../desktop/architecture.md#server-events).
5. Decide what the UI reloads after a `resync`, because a lost event is not sent again.
