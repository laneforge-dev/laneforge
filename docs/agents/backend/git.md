# Git module

## Purpose

`Laneforge.Git` is the only code that starts `git` or `gh`. Undo, retries, error classification and metrics therefore exist once.

## Structure

- `IGit`: inspect the installation (at least Git 2.38, needed for `merge-tree --write-tree`), locate a repository, open an `IGitRepository` for a path, begin, undo and finalize transactions.
- `IGitRepository` groups commands into `Worktree`, `Branch`, `Stash` and `Remote`.
- `IGitHub` opens an `IGitHubRepository` with `Auth`, `Pr` and `Issues`, on top of the user's own `gh` login.
- `IConflictRadar` compares lanes and finds overlaps.

Inside, `GitContext` runs every command through the same rule: journal, accepted exit codes, retries on lock contention, error classification, metric.

## Rules

- Every call names a member of `GitCommand` or `GhCommand`. Its attribute declares the command words and how to undo and finalize it.
- Git failures are typed exceptions with codes from `GitErrorCodes`. Callers never read stderr.
- A `gh auth status` that times out does not count as signed out. The next `gh` command reports a real sign-out.
- Git runs with raw output, because NUL-separated output must stay intact.
- App holds the repository lock until its unit of work commits. Git locks only per command.

### Base branch

When the user names none: the branch of `origin/HEAD` if it exists locally, else `main`, else `master`, else the checked-out branch. A repository without a commit has no base branch and cannot be added.

### Transactions

What a command does inside a unit of work depends on its `GitUndo` value:

| Value | Behavior |
|---|---|
| `Supported` | Writes an undo entry before it runs |
| `NotNeeded` | Just runs |
| `NotPossible` | Throws `GitCommandNotTransactionalException` |

`GitFinalize.Required` adds a finalize entry that runs after the commit. Commands such as `Push`, `BranchDelete`, `WorktreeRemove` and `Rebase` are `NotPossible` because they cannot be undone. `Switch`, `WorktreeMove`, `WorktreeUnlock` and `Reset` run only inside undo and finalize steps.

Undo and finalize are idempotent and check their preconditions. A blocked step throws, stays in the [journal](persistence.md#operations-journal) and is retried by recovery.

### Lane creation in two phases

1. **Prepare:** a pending ref and a detached, locked worktree in a staging folder. The user sees nothing yet.
2. **Finalize:** publish the branch, switch the worktree to it, unlock it and move it to its final path.

A crash before the commit removes the staging area. A crash after it completes the lane.

### Merge and pull

Both first run `merge-tree --write-tree`. If that reports conflicts, nothing changes. A merge that still stops is aborted.

## Extending

**New Git command:** add the enum member with its attribute, then the method on the matching group. Choose `NotPossible` unless an undo handler restores the exact state.

**New parser:** implement `IGitParser<TResult>` on `ReadOnlySpan<byte>`, run it with `GitContext.ReadAsync`, use no LINQ and create strings only for returned fields. Register it with `[SingletonService]`, because it is resolved through `IGitParserFactory`.

Also affected: `FakeGit` or `FakeGitHub` in `Laneforge.Testing`, and the fake `gh` of the [real E2E tests](../e2e.md#fake-agents).
