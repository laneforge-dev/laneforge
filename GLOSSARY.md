# Laneforge

Laneforge is a local desktop app for monitoring and controlling coding agents across isolated Git worktrees.

## Language

**Repository**:
A registered Git repository, identified by its **Main worktree**. It is the only entry point for work: Laneforge manages only work inside a registered **Repository**. The Repositories page lists each one with its **Lanes**, its radar and their diffs.
_Avoid_: repo (in code and copy), project

**Main worktree**:
The primary working directory of a **Repository**, as opposed to its linked worktrees; a **Repository** is always located through it, even from a linked worktree.
_Avoid_: root, repository path

**Base branch**:
The branch every **Lane** of a **Repository** is compared against. Unless one is named it is `main`, else `master`, else the remote's default branch (`origin/HEAD`), else the branch checked out; it must have commits.
_Avoid_: trunk, target branch

**Lane**:
One isolated unit of agent work in a **Repository**. A branch lane has a branch, usually with its own worktree on `lf/<name>`, that the radar compares against the **Base branch**. An **Output lane** has no branch or worktree. A **Lane** is how you reach agent work: its view holds one chat over all its **Sessions**, with a divider per run, plus either a diff or its outputs. A **Lane** may exist without a **Session**: New lane… creates one empty, and an agent started later reuses it. Prompting from a **Repository** always creates a **Lane** first; no agent starts on the **Main worktree**. The "main" **Lane** holds sessions imported from the **Main worktree**; it is read-only.
_Avoid_: workspace, track

**Main lane**:
The **Lane** of a **Repository**'s **Main worktree**. Every **Repository** has exactly one; it cannot be archived or deleted, and no other **Lane** can be named "Main".
_Avoid_: root lane, default lane

**Output lane**:
A **Lane** for non-code work such as research, reports, diagrams, images, and PDFs. It has a read-only snapshot of its **Base branch** and a separate writable output folder outside Git. Its files can be reviewed in Laneforge, exported, or delivered into a branch lane for normal Git review. It never writes to the **Main worktree**.
_Avoid_: artifact lane, media lane, non-code lane

**Lane Git**:
The Git actions in a **Lane**'s header: commit, discard, update from the **Base branch**, pull, push, create or merge a **Pull request**, and merge locally into the **Base branch** on the **Main worktree**. They run the installed `git` with the user's Git config, never while the **Lane**'s agent runs, and refuse the **Main worktree** itself.
_Avoid_: source control, VCS panel

**Pull request**:
A GitHub pull request for a **Lane**'s branch, created and merged through the GitHub CLI (`gh`). Its number, state, checks and review show in the **Lane**'s header and refresh every minute while the **Lane** is open. Once Laneforge merges it, or GitHub reports it merged, Costs counts the **Lane** as merged, also after a squash or rebase merge.
_Avoid_: PR (in copy), merge request

**Merge locally**:
Merging a **Lane**'s branch into the **Base branch** in the **Main worktree** with a merge commit, without pushing. It runs only when the **Main worktree** is clean, on the **Base branch** and the **Lane** is not behind it, so conflicts never reach the **Main worktree**.
_Avoid_: local merge, fast-forward

**Session**:
One agent run that powers a **Lane**, from its first prompt until it is archived. It is never a navigation item, card or row of its own: you open it through its **Lane**, and Cockpit, Needs you, Costs and Optimization show its **Lane** instead. A managed **Session** was started by Laneforge in its own **Lane**; an observed **Session** was started elsewhere and is read from the agent's local logs. An observed **Session** shows only once it is imported, and a **Session** outside a registered **Repository** is never shown.
_Avoid_: agent (when meaning the conversation), chat, thread

**Archive**:
Hiding a **Lane**'s **Sessions** from the tree and Cockpit while keeping everything: chats, costs, transcripts, worktree and branch. "Show archived" lists them again, and Unarchive lane restores them.
_Avoid_: hide, close

**Delete**:
Removing a **Lane**'s **Sessions** for good: their rows, events and attachments in Laneforge (their priced usage stays, so Costs and budgets still count it under "Deleted lanes"), their Claude Code or Codex transcripts on disk, and, when asked, the **Lane**'s worktree and `lf/<name>` branch and the agent's other files for those **Sessions**. A deleted **Session** is remembered by its agent id and never imported again. On the "main" **Lane** only the chat is deleted. "Delete when finished" waits for a running agent to end its turn or wait for input; until then the **Lane** shows as deleting and the deletion can be cancelled.
_Avoid_: remove (for chats), purge, clear

**Import**:
Attaching an observed **Session** to its **Repository** so it shows in its **Lane**: the branch **Lane** of its worktree, or the read-only "main" **Lane** for the **Main worktree**. "Import sessions…" lists the Claude Code and Codex sessions of the last 30 days by folder; a Git folder that is not registered can be added, and a folder without Git can be initialized first. Importing again changes nothing.
_Avoid_: adopt, attach (in copy), sync

**Folder scan**:
"Scan a folder…" under "Add repository…": lists the Git repositories up to three levels inside a chosen folder, with their current branch and last commit, and adds the selected ones as **Repositories**. Hidden folders, `node_modules`, linked worktrees and repositories nested inside another are skipped. Registered ones are shown but can't be selected; a repository without a **Base branch** (no commits yet) can't be added. The scan can be cancelled.
_Avoid_: import (for repositories), discover (in copy)

**Session discovery**:
The setting "Discover sessions automatically", off by default. When on, every new observed **Session** inside a registered **Repository** is imported as soon as its log appears. It never imports sessions outside a registered **Repository**.
_Avoid_: auto-import, watching

**Live session**:
A **Session** whose agent process is running and connected to Laneforge: a managed run started by Laneforge, or a terminal session whose hooks report to the **Host**. A **Lane** has at most one managed live session at a time.
_Avoid_: active agent, process

**Exclusive agent**:
An agent whose session belongs to one process at a time (Claude Code). Laneforge reaches a terminal session of it only through its hooks, and must take it over before sending to it directly.
_Avoid_: single-process agent

**Shared agent**:
An agent whose session several clients can attach to at once (Codex app-server daemon). Laneforge delivers messages to a terminal session of it directly.
_Avoid_: multi-client agent

**Live channel**:
The hook connection of a terminal session of an **Exclusive agent**: open from its session start until its session end. Messages for it can only be queued while it is open.
_Avoid_: socket, pipe

**Queued message**:
A message typed in Laneforge for a terminal session of an **Exclusive agent**. It is stored until the agent's next `wait` or `stop` hook takes it as the next prompt, survives a restart, and can be cancelled until then.
_Avoid_: pending message, draft

**Pending input**:
A question an agent waits on: an approval, a plan, a choice or an elicitation. It comes from a managed run or from a hook of a terminal session, shows in Needs you, and closes when answered in Laneforge or elsewhere, or when it expires.
_Avoid_: prompt (for questions), permission

**Terminal handoff**:
Moving a terminal session of an **Exclusive agent** into Laneforge ("Continue here") and back ("Return to terminal"): the terminal's launcher stops its process, Laneforge resumes the session as managed, and returning gives it back to the launcher.
_Avoid_: take-over (in copy), migrate

**Host**:
The running Laneforge backend process that the desktop app starts and local clients talk to.
_Avoid_: sidecar, server, backend (when meaning the running process)

**Discovery file**:
The file a running **Host** publishes so local clients (hook scripts, CLI, launcher) can find and authenticate to it; it exists only while that **Host** runs.
_Avoid_: hook file, hook.json (as a concept name)

**Unit of work**:
One atomic write in the backend: store changes, Git steps and events that either all take effect on commit or none do.
_Avoid_: transaction (when meaning the whole unit), save

**Operation**:
The journal entry of a **Unit of work** that ran Git steps: it records how to undo each step before it runs and how to finalize after commit, so a crash can be repaired at the next start.
_Avoid_: job, git transaction (as a concept name)

**Cleanup pending**:
The state of a deleted or removed item whose files could not be removed yet, for example because they are locked. Laneforge tries again at the next start.
_Avoid_: failed delete, zombie

**Client event**:
A message the **Host** pushes to the desktop app over its event stream after a change is committed.
_Avoid_: server event, notification, SSE message (as a concept name)

**Resync**:
The **Client event** that tells the desktop app it missed events and must reload its state instead of replaying them.
_Avoid_: reconnect, refresh event

**Media**:
An image or file that belongs to an agent session, registered once per session with every source it came from (tool, generated, written, mentioned, sent).
_Avoid_: artifact, asset

**Output**:
**Media** the agent produced for the user: generated, sent, written outside the worktree, or mentioned in its text; images the agent only looked at are not outputs.
_Avoid_: result, deliverable (as a concept name)

**Blob**:
Content-addressed bytes in the local blob store, referenced by **Media** and attachments.
_Avoid_: file (when meaning stored bytes)

**Share**:
An agent handing a file or image to the user with the `share_file` tool; shared **Media** has the source sent.
_Avoid_: upload, send file

**Managed session**:
An agent session Laneforge runs itself: it starts the agent process and the user writes to it from Laneforge.
_Avoid_: owned session, Laneforge session

**Observed session**:
An agent session started in a terminal that Laneforge reads from the vendor's logs; the user can watch it but not write to it.
_Avoid_: external session, terminal session (as a concept name)

**Agent id**:
The stable text that names an agent everywhere in Laneforge, such as `claude-code` or `codex`. It is data, not a fixed list, so adding an agent does not change other code.
_Avoid_: vendor, agent type

**Agent readiness**:
The latest check that an agent executable exists, is supported and signed in, and has current trusted hooks. `Not ready` blocks that agent; warnings and failed checks keep it usable. Codex daemon problems are warnings because managed sessions can fall back to a per-session app-server.
_Avoid_: health, availability (when naming the check)

**Live mode**:
How Laneforge writes to a session started outside it. Shared mode can deliver through the agent while its original client stays connected; exclusive mode requires a **Take-over** first.
_Avoid_: session mode, attach mode

**Hook kind**:
An agent-neutral Laneforge hook event such as session start, stop, permission request, or share file. Each agent maps its vendor hook names and payloads to these kinds.
_Avoid_: hook name (when meaning the cross-agent event)

**Take-over**:
Turning an **Observed session** into a **Managed session**, so Laneforge becomes its only writer; the user confirms first while the terminal still writes.
_Avoid_: continue (as a concept name), adopt, import

**Resumable**:
The status of a **Managed session** without a running agent process that the next message resumes; set by a **Take-over** and by reopening the app after the session was idle.
_Avoid_: idle (which means a running process waiting between turns), paused, stopped
