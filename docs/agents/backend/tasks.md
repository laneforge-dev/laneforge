# Tasks

## Purpose

A task is planned work in one repository. Tasks are local and are the source of truth. GitHub issues are an optional link, not a sync.

## Rules

### Identity

- The key `API-12` is a prefix plus a number. The row stores both parts; the key is composed for display.
- A repository can have several prefixes, one of them is the default for new tasks. The user chooses them: 2 to 6 uppercase letters or digits. The first task needs one.
- Each prefix counts its own numbers under `RepositoryWriteLock`. Numbers are never reused. A prefix is unique across all repositories.
- Removing a prefix moves its tasks to the default one, where they get new keys. The default can be removed only when it is the last prefix and the repository has no tasks.
- Removing a prefix or its repository retires the prefix: `RetiredTaskPrefixRecord` keeps its next number, and the prefix continues from there when any repository adds it again. A prefix that was never used starts at 1.

### Changes

- Every change by a user, an agent or the workflow goes through `TaskEditor.EditAsync`. Archiving, purging and removing a prefix change many rows at once and write them directly. It takes `TaskWriteLock`, checks the revision, raises it and publishes `task.updated` or `task.removed`.
- Edits that could overwrite someone else's change send the revision they saw: update, move, archive, delete, restore, refresh from an issue. A mismatch throws `TaskRevisionConflictException` with the current task. Ticking an item, attachments, links and automation raise the revision without checking it.
- `TaskRank` orders tasks inside a status with a text key, so a move writes only one row. Priority does not sort. New and automatically moved tasks go to the top.
- "Needs you" is no status. It is derived from the pending inputs of the linked lanes.

### Workflow

`TaskWorkflow` moves a task only forward and never out of `Done`, `Cancelled`, the archive or the trash. Manual moves are always allowed.

| Event | Status |
|---|---|
| A lane is linked | `InProgress` |
| A pull request is opened for a linked lane | `Review` |
| A linked lane is merged, and every other one is merged, archived or deleted | `Done` |

Only a merge triggers `Done`. Archiving or deleting the last open lane does not move the task.

`TaskWorkflowReconciler` repeats linking and merging at startup for events a crash lost, not the pull request. That is safe because automation only moves forward.

### Lanes

- A task can have several lanes. A lane carries several tasks only when it was started from all of them together, at most 20, all from its repository. Linking runs under `TaskLaneLock`.
- `StartTaskLane` creates the lane, links it and optionally starts an agent with a prompt built by `TaskPrompt`. If linking fails, the lane is discarded. If the agent does not start, the lane stays and the response carries the problem.

### Attachments

Task and session share the same attachment row, see [media](media.md#attachments). Starting a lane links the files of the task to the session without copying them.

### Archive and trash

Closed tasks are archived after 14 days, deleted ones are purged after 14 days. The attachment sweep then removes their files.

### GitHub issues

- Import, link and refresh go through `IGitHub.Issues`. Refresh overwrites title and description once, on request.
- A pull request of a linked lane gets `Closes #<number>` through `IPullRequestBodyAdditions`.

### Agents

Agents reach tasks through the [MCP tools](cli.md#mcp-tools). `AgentTaskResolver` finds the task from the calling session and its lane. An agent cannot set a status, start a lane, archive or delete. `task_create` always creates in `Backlog`. A lane with several tasks offers the agent only the first one. `task_attach` accepts only files whose real path, with links and junctions resolved, is inside the worktree of the lane.

## Also affected

A new task field touches `TaskItemRecord` and a migration, the task contract and `Mapper`, `TaskEditor` input, the MCP tools if agents may see it, and in the UI `domain/tasks/`, `features/tasks/` and the filters. Limits are in `TaskLimits`.
