# Glossary

One term per concept, in code, copy, issues and docs. Each entry gives the meaning, the name in code and the words to avoid. Change this file together with the code when a term changes.

## Places

**Home**: The start page. It lists the active lanes of every repository, grouped by repository, and shows which need the user.
Code: `HomePage`, route `home`. Avoid: Cockpit, Inbox, dashboard.

**Needs you**: The state of a lane that waits for an answer or approval by the user, or that has a conflict. A task needs you only when one of its lanes waits for an answer or approval.
Code: `needsYou`, derived from pending inputs. Avoid: attention queue, blocked.

**Overlap**: Two or more lanes that change the same file. It is a conflict when they change the same lines. The Overlap tab of a repository shows it.
Code: `Overlap`, `Radar`. Avoid: collision; radar in user-facing copy.

## Workspaces

**Repository**: A registered Git repository, identified by its main worktree. Laneforge manages only work inside registered repositories.
Code: `RepositoryRecord`. Avoid: repo in copy, project.

**Main worktree**: The primary working directory of a repository, as opposed to its linked worktrees.
Code: `RepositoryRecord.Path`. Avoid: root.

**Base branch**: The branch the lanes of a repository are compared with. [How it is chosen](backend/git.md#base-branch).
Code: `BaseBranch`. Avoid: trunk, target branch.

**Lane**: One isolated unit of agent work in a repository. It is how the user reaches sessions, changes and outputs, and it can exist without a session.
Code: `LaneRecord`. Avoid: workspace, track.

**Main lane**: The lane of the main worktree. Every repository has exactly one. It is read-only and cannot be archived or deleted.
Code: `LaneKind.Main`. Avoid: root lane, default lane.

**Branch lane**: A lane with its own branch, by default `lf/<name>`, and its own worktree.
Code: `LaneKind.Branch`. Avoid: feature lane.

**Output lane** (planned): A lane for work that is not code, with a read-only snapshot of the base branch and a separate output folder. [Issue 7](https://github.com/laneforge-dev/laneforge/issues/7).
Avoid: artifact lane, media lane.

**Lane status**: `Publishing` while the worktree is not in place, `Ready`, `Deleting` once a deletion is decided, `Deleted`.
Code: `LaneStatus`. Not to be confused with the status shown on Home, which comes from the sessions.

**Archive**: Hiding a lane, a session or a task while keeping all of it. It can be restored.
Code: `ArchivedAt`. Avoid: close, hide.

**Delete a lane**: Removing its sessions, their agent transcripts on disk and, if chosen, the agent's other files, the worktree and the branch. `Now` starts at once. `WhenIdle` waits until the agents are done and can be cancelled until then.
Code: `LaneDeletionRecord`, `LaneDeletionStatus`. Avoid: remove, purge, clear.

**Lane Git**: The Git actions of a lane: commit, discard, pull, push, update from base, merge locally, pull request.
Code: `LaneGit`. Avoid: source control, VCS.

**Merge locally**: Merging the branch of a lane into the base branch in the main worktree, without pushing.
Code: `MergeLaneLocallyCommand`. Avoid: fast-forward.

**Pull request**: A GitHub pull request for the branch of a lane, created and merged through `gh`.
Code: `PullRequest`. Avoid: PR in copy, merge request.

**Resolve with agent**: Handing the conflicted files of a refused pull or update to the agent of the lane.
Code: `ConflictPrompt`. Avoid: auto-merge.

**Folder scan**: Finding the Git repositories inside a chosen folder in order to add several at once.
Code: `DiscoverRepositoriesQuery`. Avoid: import, for repositories.

## Tasks

**Task**: Planned work in one repository. It is local; a GitHub issue is only an optional link.
Code: `TaskItemRecord`. Avoid: ticket, issue, to-do.

**Task prefix** and **task key**: A repository has one or more prefixes chosen by the user, one of them the default. Prefix and number form the key, such as `API-12`. A removed prefix is retired: its next number is kept, so no key is given twice.
Code: `RepositoryTaskPrefixes`, `RetiredTaskPrefixes`, `TaskKey`. Avoid: project key.

**Task status**: Backlog, To do, In progress, Review, Done, Canceled.
Code: `Backlog`, `Todo`, `InProgress`, `Review`, `Done`, `Cancelled`. Avoid: column, as a concept.

**Label**: A named color that groups tasks. It belongs to one repository.
Code: `TaskLabelRecord`. Avoid: tag, category.

**Trash**: Deleted tasks that can still be restored for 14 days.
Code: `DeletedAt`. Avoid: bin.

## Sessions

**Session**: One agent conversation in a lane. It has no navigation item of its own; the user opens it through its lane.
Code: `AgentSessionRecord`. Avoid: chat, thread, agent, when meaning the conversation.

**Managed session**: A session whose agent process Laneforge runs.
Code: `AgentSessionKindContract.Managed`. Avoid: owned session.

**Observed session**: A session started outside Laneforge and read from the agent's log. With the plugin installed it also accepts messages from Laneforge.
Code: `AgentSessionKindContract.Observed`. Avoid: external session.

**Resumable**: A managed session without a process, which the next message resumes. The app shows it like an idle session.
Code: `AgentSessionStatusContract.Resumable`. Avoid: idle, which means a waiting process; paused.

**Import**: Attaching an observed session to the lane of its worktree, or to the main lane.
Code: `ImportSessionsCommand`. Avoid: adopt, sync.

**Session discovery**: The setting that imports new observed sessions in registered repositories automatically. Off by default.
Code: `DiscoverSessions`. Avoid: auto-import, watching.

**Take-over**: Turning an observed session into a managed one, so that Laneforge is its only writer. The app calls it "Continue in Laneforge".
Code: `ContinueSessionCommand`. Avoid: adopt, import.

**Terminal handoff**: The part of a take-over in which the terminal launcher stops its process, and the way back to the terminal.
Code: `TerminalLease`. Avoid: migrate.

**Live session**: A session whose agent process is running and connected to Laneforge.
Code: `LiveSession`. Avoid: active agent.

**Live channel**: The hook connection of a terminal session of an exclusive agent, from its start to its end.
Code: `LiveChannels`. Avoid: socket.

**Queued message**: A message for a terminal session that waits until the next hook of the agent takes it.
Code: `LiveMessageRecord`. Avoid: pending message, draft.

**Pending input**: A question an agent waits on: an approval, a plan, a choice or a form.
Code: `PendingInputs`. Avoid: prompt, permission.

## Agents

**Agent**: A coding agent Laneforge works with, such as Claude Code or Codex.
Code: `IAgent`. Avoid: vendor, model.

**Agent id**: The stable text that names an agent, such as `claude-code`. It is data, not a fixed list.
Code: `AgentId`. Avoid: agent type.

**Agent readiness**: The latest check of executable, version, sign-in and plugin.
Code: `AgentReadiness`. Avoid: health.

**Live mode**: How Laneforge writes to a session started outside it. An **exclusive agent** gives a session to one process at a time, a **shared agent** lets several clients attach.
Code: `AgentLiveMode`. Avoid: attach mode, multi-client agent.

**Plugin**: The Laneforge extension installed in an agent. It provides the hooks and the MCP tools.
Code: `plugins/`. Avoid: hooks, in copy.

**Hook kind**: The agent-neutral name of an event a plugin reports, such as session start or permission request.
Code: `AgentHookKind`. Avoid: hook name.

**Usage limits**: The account limits of an agent, such as the 5-hour and the weekly window. The last good reading is kept.
Code: `UsageLimits`. Avoid: quota, budget.

**Cost record**: One priced usage event. It is never priced again.
Code: `CostRecord`. Avoid: bill.

## Files

**Attachment**: A file the user gives to an agent or a task.
Code: `AttachmentRecord`. Avoid: upload.

**Media**: An image or file that belongs to a session, with every source it came from.
Code: `SessionMediaRecord`. Avoid: artifact, asset.

**Output**: Media the agent produced for the user. Images it only looked at are no outputs.
Code: `Outputs` in the UI. Avoid: result, deliverable.

**Share**: An agent handing a file to the user with the `share_file` tool.
Code: `AgentHookKind.ShareFile`. Avoid: send.

**Blob**: Stored content addressed by its hash.
Code: `IBlobStore`. Avoid: file, when meaning stored bytes.

## System

**Host**: The running backend process that the app starts and local clients talk to.
Code: `Laneforge.Server`, `laneforge-host`. Avoid: sidecar and server, when meaning the running process.

**Discovery file**: The file in which a running host publishes port, token and process id for local clients.
Code: `LANEFORGE_HOOK_FILE`. Avoid: hook file.

**Unit of work**: One write that covers store changes, Git steps and events. All take effect or none.
Code: `IUnitOfWork`. Avoid: transaction, when meaning the whole unit.

**Operation**: The journal of a unit of work with Git steps, used to undo or finish it after a crash.
Code: `OperationRecovery`. Avoid: job.

**Client event**: A message the host sends to the UI after a change is committed.
Code: `IClientEvent`. Avoid: notification.

**Resync**: The client event that tells the UI it missed events and must reload.
Code: `resync`. Avoid: reconnect, refresh.
