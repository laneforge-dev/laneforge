# Sessions

## Purpose

A session is one agent conversation in a lane. Laneforge either runs it itself (managed) or reads it from the agent's logs (observed). Terms are defined in the [glossary](../glossary.md#sessions).

## Structure

| Place | Holds |
|---|---|
| `Sessions/<UseCase>/` | Start, send, stop, archive and the other use cases |
| `Sessions/Runtime/` | `LiveSessions` and the run loop of managed processes |
| `Sessions/Events/` | `AgentEventApplier`, which turns agent events into rows, costs, media and client events |
| `Sessions/PendingInputs/` | Approvals and questions an agent waits on |
| `Sessions/Observed/` | Reading, importing and discovering sessions started elsewhere |
| `Live/` | The terminal side: hooks, live channels, queued messages, terminal handoff |

```mermaid
graph LR
  Process[Managed process] --> Loop[Run loop] --> Applier[AgentEventApplier]
  Log[Agent log] --> Ingest[ObservedIngestion] --> Applier
  Hook[Plugin hook] --> Cli[laneforge-cli] --> Live[ILiveApp] --> Ingest
  Applier --> Work[Unit of work] --> UI[Client events]
```

## Rules

- **One live run per lane.** `LiveSessions` holds the lane lock for the whole run. A second start fails with `Lane.Busy`.
- **A session never changes its lane.** The lane is bound at start or import. Only a session that was removed with its repository gets a new lane, when it is imported again.
- **One writer per session.** Applying events and changing a live session takes `SessionWriteLock`. Use cases that change the run of an existing session, such as send, stop, clear, archive and take-over, take `SessionLifecycleLock` first. Creating a row, and marking the sessions of a lane or repository as deleted, need neither.
- **One reader per log.** Reading and applying a log runs under `ObservedSourceLock`. The lock order is import, source, session write. Code that holds the session write lock never starts an ingest, else two callers wait for each other.
- **Events are applied only through `AgentEventApplier`** inside a unit of work.
- **App never checks an agent name.** It reads the descriptor, see [agents](agents.md#rules).
- Every use case that starts agent work checks readiness through `IAgentAvailability` first.

### Status

`Idle` means the agent process runs and waits between turns. `Resumable` means there is no process and the next message resumes the session through its external id. Keep them apart: code that needs a process relies on `Idle`.

| Situation | New status |
|---|---|
| Take-over | `Resumable` |
| Start of the host: was `Idle` with an external id | `Resumable` |
| Start of the host: was `Starting`, `Running`, or `Idle` without an external id | `Stopped` |
| Stop by the user | `Stopped` |

A graceful shutdown does not store the `Stopped` event of the processes it ends, so the last status survives and the table applies at the next start.

### Observed sessions

- The job reads logs that changed. It creates sessions for unknown logs only when the setting `DiscoverSessions` is on, and only inside registered repositories.
- A hook can also find its session through `ObservedIngestion.FindForHookAsync`, or import it if `DiscoverSessions` is on.
- A deleted session is remembered by its external id and not imported again. A session that was removed together with its repository comes back when the repository is registered again.
- A completed or aborted turn makes the session idle. Only a completed one marks a response as ready. A response of an imported session that already stopped counts as read.

### Messages to a terminal session

- Exclusive agent: the message is stored by `LiveMessageQueue` and handed over by the agent's next `wait` or `stop` hook. It survives a restart.
- Shared agent: it is delivered directly through `IAgentLiveSessions.DeliverAsync`.
- "Continue in Laneforge" is a terminal handoff: the launcher stops its process and Laneforge resumes the session as managed.

### Pending inputs

A hook registers its waiter before the input becomes visible, else a fast answer is lost. Resolved inputs are pruned by a job.

## Also affected

A new session status or event needs changes in Contracts, `Mapper`, the CLI printers, the UI status labels in `components/lanes/` and `domain/lanes/`, and `SessionRecovery`.
