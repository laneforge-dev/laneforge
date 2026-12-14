# Resumable session status

Status: accepted (#61)

## Context

A **Managed session** is `Idle` while its agent process waits between turns. The host relies on that: `Idle` is one of the active statuses, and on startup it marks every managed `Idle` session without a live process as `Stopped`. A graceful shutdown also stopped every process, which emitted `Stopped`.

A **Take-over** changes only the session row; no process runs until the next message. It used to set `Stopped`, and the cockpit hides stopped managed sessions, so a card vanished right after a take-over from the cockpit. For the same reason every idle managed session dropped out of the cockpit after the app was reopened.

Reusing `Idle` for "no process" would make `Idle` mean two things for every consumer (status labels, End session, cost insights, the startup sweep).

## Decision

- Add the session status `Resumable` (SQLite text `resumable`, contract and UI value `Resumable`): managed, no process, the next message resumes the vendor session through its external session id.
- A **Take-over** sets `Managed + Resumable`.
- On host startup (the `SessionRecovery` step of `IAppStartup`, stage `Sessions`, before the startup gate opens), a managed `Idle` session with an external session id and no live process becomes `Resumable`. Interrupted `Starting` or `Running` sessions, and `Idle` sessions without an external session id, become `Stopped`, because a turn was cut off or there is nothing to resume.
- On graceful host shutdown the `Stopped` event of each stopped process is not stored, so the last status survives and the startup rule above applies. Stopping the process also ends a running turn, which stores `Idle` first, so a session that was `Running` at a graceful shutdown comes back `Resumable` too. Only a crash leaves `Starting` or `Running` behind, and those become `Stopped`.
- An explicit Stop or End session still sets `Stopped`, also from `Resumable`.
- The UI shows `Resumable` as "Ready to continue" ("Response ready" when unread) and keeps it in the cockpit.
- Existing `Stopped` rows are not migrated: it is unknown which of them were idle.

## Consequences

- The cockpit shows the same sessions before and after reopening the app.
- `Idle` keeps meaning a running process, so consumers that need a live process stay correct.
- Every status switch (host, contract, CLI, UI) must handle `Resumable`.
