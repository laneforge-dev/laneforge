# Output lanes

Status: accepted (#91)

## Context

Branch lanes are the safe unit for code changes because their worktree and branch keep agents away from the Main worktree. Non-code work such as research, reports, diagrams, images, and PDFs needs the same lane-first chat, cost, and review flow, but creating a Git branch for every generated file adds Git concepts where they do not help.

An agent may still need repository context. Giving it the Main worktree as its working directory would let it modify the user's checkout, and filesystem permissions on that checkout would be fragile across platforms and agent tools.

## Decision

- Add **Output lane** as a second Lane kind. It belongs to one Repository and Base branch but has no Git branch, worktree, diff, pull request, or overlap state.
- Store it outside Git under Laneforge's application data, keyed by stable repository and lane IDs. Its workspace has two roots:
  - `repository/`: a fresh snapshot of the selected Base branch, created without `.git`, then made read-only. It contains committed files only.
  - `outputs/`: the only writable root and the destination for files the agent creates.
- Build the repository root by copying or reflinking an exported Git tree. Never hard-link it and never change permissions on files from the Main worktree. Refreshing the snapshot is an explicit action and refuses while an agent turn runs.
- Launch the agent in the output workspace with the repository snapshot available for reading and the output folder available for writing. Laneforge rejects output paths that escape `outputs/`; process sandboxing remains an agent/runtime responsibility.
- Review outputs in the Lane view. Render images, Markdown, PDF, text, and code inline. Unknown binary files show metadata with Open and Reveal actions.
- Deliver selected files in two ways:
  - **Deliver to branch lane…** copies them into a new or existing branch lane, where the normal diff and Git flow applies. This is the primary repository delivery path.
  - **Export…** copies them to a user-selected folder outside Laneforge.
  Direct delivery to the Main worktree is not offered.
- Show Output lanes beside branch lanes in the repository tree with a distinct file icon and output count. Repository radar lists them but excludes them from overlap analysis.
- Show their active Session cards in Cockpit with an Output lane label and output count. Needs You behavior is unchanged.
- Attribute usage and cost to the Output lane. Costs distinguishes the terminal outcome **Delivered** from **Merged**, and includes both in completed-lane metrics.
- Archiving keeps the chat, snapshot, outputs, and costs. Deleting removes the lane workspace and chat; priced usage remains under deleted lanes like other Lane kinds.

## Consequences

- Non-code work follows the same lane-first navigation and accounting model without pretending to be a Git change.
- Agents can inspect a predictable committed repository state without gaining a write path to the Main worktree.
- Repository delivery always passes through a branch lane and its existing review safeguards.
- Snapshot creation consumes extra time and disk space. Large repositories need progress, cancellation, and cleanup in implementation.
- Files written through undeclared external tools cannot be fully contained by the output-path check; stronger process sandboxing can be added independently.

Note (backend refactor #69): Output lanes reuse the lane row (`LaneKind.Output`); the radar skips them.
