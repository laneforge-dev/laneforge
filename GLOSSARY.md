# Laneforge

Laneforge is a local desktop app for monitoring and controlling coding agents across isolated Git worktrees.

## Language

**Repository**:
A git repository Laneforge watches, identified by its **Main worktree**.
_Avoid_: repo (in code and copy), project

**Main worktree**:
The primary working directory of a **Repository**, as opposed to its linked worktrees; a **Repository** is always located through it, even from a linked worktree.
_Avoid_: root, repository path

**Base branch**:
The branch every **Lane** of a **Repository** is compared against; `main`, else `master`, unless one is named.
_Avoid_: trunk, target branch

**Lane**:
One line of work in a **Repository**, a branch or a worktree, that the radar compares against the **Base branch**.
_Avoid_: workspace, track

**Host**:
The running Laneforge backend process that the desktop app starts and local clients talk to.
_Avoid_: sidecar, server, backend (when meaning the running process)

**Discovery file**:
The file a running **Host** publishes so local clients (hook scripts, CLI, launcher) can find and authenticate to it; it exists only while that **Host** runs.
_Avoid_: hook file, hook.json (as a concept name)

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

**Take-over**:
Turning an **Observed session** into a **Managed session**, so Laneforge becomes its only writer; the user confirms first while the terminal still writes.
_Avoid_: continue (as a concept name), adopt, import

**Resumable**:
The status of a **Managed session** without a running agent process that the next message resumes; set by a **Take-over** and by reopening the app after the session was idle.
_Avoid_: idle (which means a running process waiting between turns), paused, stopped
