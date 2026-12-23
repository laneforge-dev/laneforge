# Workspaces

## Purpose

`Workspaces/` owns repositories, lanes, lane Git actions, the radar behind Overlap, and opening an editor.

## Structure

| Folder | Holds |
|---|---|
| `Repositories/` | Register, initialize, discover and remove repositories, branches, task prefixes |
| `Lanes/` | Create, rename, archive and delete lanes, read files and diffs, record merges |
| `LaneGit/` | Commit, discard, pull, push, update from base, merge, pull requests |
| `Radar/` | Compare lanes with the base branch and with each other |
| `Editors/` | Detect and start an editor |

## Rules

- Every repository has exactly one main lane, its own checkout. Lane Git actions, archive and delete refuse it.
- A branch lane has its own worktree under `ILaneforgeDirectories.Worktrees`. Its default branch is `lf/<name>`.
- Lanes are rows with Guid ids. Never derive an id from a name or branch.
- A change to Git and the database together goes through a [unit of work](persistence.md#operations-journal). Changes to Git alone run under `RepositoryWriteLock`.
- A lane Git action calls `LaneGitTargets.EnsureIdle` and refuses while an agent works in the lane.
- Handlers let Git errors through, except to give one a clearer code, such as a branch name that is taken. Only the radar job turns one into an error on its snapshot, so one broken repository does not stop the others.
- Removing a repository is a soft delete of the repository, its lanes and sessions. Cost records and worktrees on disk stay. Registering the path again creates a new row.

### Lanes only move forward

| Status | Meaning | Finished by |
|---|---|---|
| `Publishing` | Committed, worktree not at its final place yet, hidden from the user | `LanePublisher` |
| `Ready` | Usable | |
| `Deleting` | Deletion is decided and cannot be cancelled | `LaneDeletionProcessor` |
| `Deleted` | Gone | |

A handler never rolls back a lane in `Publishing`. A deletion requested with `WhenIdle` stays `Waiting`, and can be cancelled, until the agents of the lane are idle and quiet. `LaneCleanup` is the only code that removes a single lane; `RepositoryCleanup` removes all lanes of a repository. `LaneCleanup` always deletes the agent transcripts; `RemoveAgentFiles` covers only the agent's other files. `LaneRecovery` resumes both after a restart.

### Conflicts

Pull and update from base change nothing when they would conflict. They return the conflicted files and a prompt the UI can hand to the agent of the lane. Merge locally requires a clean main worktree on the base branch and a lane that is not behind it, so a conflict never reaches the user's checkout.

### Radar

- Ask for a refresh only through `RadarSignals`: `Bump(laneId)` when a lane changed, `Request(repositoryId)` otherwise.
- `RadarRefresher` reads only lanes whose state changed, runs once per repository at a time and shares a limited number of parallel reads across repositories.
- It publishes `radar.updated` only when the snapshot differs.

## Events

Workspaces raises `LaneMerged`, `PullRequestOpened` and `LanesChanged`. Others react, for example the [task workflow](tasks.md#workflow). Code that sets `MergedAt` must raise `LaneMerged`. Code that adds or removes a lane or repository must raise `LanesChanged`, else observed sessions are matched against old lanes.

## Also affected

A change to lanes usually touches `FakeGit`, the lane contracts, `domain/lanes/` and `components/lanes/` in the UI, and the lane helpers in `desktop/ui/e2e-real/support/seed.ts`.

An output lane, a lane without branch and worktree, is planned but not built: [issue 7](https://github.com/laneforge-dev/laneforge/issues/7).
