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
