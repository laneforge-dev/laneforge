# Laneforge features

The details behind the core points in the [README](../README.md). The main navigation is Home, Tasks, Repositories and Settings, with the limits meter at the bottom of the rail.

## Lanes

Every piece of agent work is a lane in a registered Git repository: an `lf/<name>` branch with its own worktree. No agent starts on the main checkout.

- Create an empty lane with New lane… (⌘N), or start one from a task with Start lane….
- A lane shows its chat and its diff behind a Chat | Diff switch; later runs appear as dividers in one chat.
- Sessions on the main checkout sit in a read-only "main" lane. Sessions outside registered repositories stay hidden.
- Add repository… (⌘⇧O) adds one repository. Scan a folder… lists the Git repositories up to three levels inside a folder (skipping hidden folders, `node_modules` and linked worktrees) and adds the selected ones at once.
- The base branch is the remote's default branch, else `main`, else `master`, else the checked-out branch.

## Repositories

Each repository has the tabs Lanes, Tasks, Overlap, Usage and Settings. The Settings tab shows its folder and base branch, manages its task prefixes and removes it from Laneforge.

## Home

Home lists the active lanes of every repository, grouped by repository. Each row shows the lane's status (Needs you, Running, Response ready, Idle, Failed), its changed files, agent and last activity. The rail badge counts the lanes that wait for an approval or an answer, or that have a conflict. A row opens the lane.

## Tasks

Tasks is a board (Backlog, To do, In progress, Review, Done) or a list across all repositories, filterable by repository, label and priority, and by "Needs you".

- Each task has a key such as `API-14`, a Markdown description with a checklist, labels, priority and attachments.
- Start lane… creates a lane for a task and can start an agent on it; a task can link several lanes, and the card shows each lane's status.
- The key starts with a task prefix, which you choose before the first task. A repository can have several prefixes and one default. Labels belong to a repository.
- Import from GitHub turns open issues into tasks. A task can also be linked to an issue later and refreshed from it on request. The pull request of its lane then closes the issue.
- With the Laneforge plugin, an agent can read its lane's task, tick checklist items and update the description.
- Archived and deleted tasks have their own views; done and canceled tasks are archived after 14 days, and deleted tasks are removed for good after 14 days.

## Chat

- Tool calls show as readable steps: commands, edits with highlighted diffs, reads, searches, web and MCP calls, tasks and to-dos.
- Approvals and questions appear as a card right above the composer: Allow once, Allow for session or Deny, or reply to deny with instructions.
- The composer switches agent, model and effort, and the permission mode.
- Unsent text stays as a draft per session and lane, also after a restart.
- Attach screenshots and other files with Attach files, drag and drop, or paste. Laneforge sends them natively where the agent supports it, else by path, and never writes them into the worktree.

## Overlap

Each repository has an Overlap tab. It compares every lane against the base branch and lists same-line edits, shared files, overlaps by file and unchecked lanes, with advice on which lane to merge first. A lane's diff marks files that other lanes also change.

## Diff

A lane shows its changed files as a tree with an inline diff, which can be expanded to the full width. Below the files are the lane's commits and stashes; each opens with its own diff.

## Lane Git

- The lane header shows how far the lane is ahead of or behind the base branch and `origin`, its uncommitted files and its pull request with checks and review.
- Update from base, Pull, Push, Create pull request, Merge locally, and Merge pull request (merge, squash or rebase) run the installed `git` with your own Git config and `gh`. A shared dialog commits uncommitted files first.
- Conflicts abort and list the files: ask the lane's agent to resolve them, or open them in your editor and finish or abort the merge from a banner. Conflicts never reach the main checkout.
- Without a GitHub remote or a signed-in `gh`, only the GitHub actions are off.
- Settings picks the editor: one Laneforge detects, or a custom command.

## Terminal sessions

- Import Claude Code and Codex sessions started in a terminal or another app with Import sessions… (repository tree, Home or ⌘K). Each lands in the lane of its worktree, or in the read-only "main" lane.
- Settings → Discover sessions automatically (off by default) imports new sessions in registered repositories on its own.
- With the Laneforge plugin installed, you can message a running terminal session from Laneforge. Continue in Laneforge takes the session over so Laneforge runs it from then on.
- Settings shows each agent's plugin status with Install plugin, Trust plugin (Codex) and a recheck.

## Agent outputs

Images and files an agent returns, generates or writes appear in the chat as thumbnails and file chips (Open, Show in folder, Copy path). Outputs lists them all for a session, with search, filters and a preview.

## Usage and limits

- The limits meter at the bottom of the rail (G U, or Show limits in the command menu) shows the account-wide Claude Code and Codex limits: 5-hour and weekly windows with reset times. `/usage` in the chat opens the same panel.
- Each repository's Usage tab lists the tokens Laneforge recorded per lane, with share and cost, by time range and agent.

## Commands, notifications and tray

- The command menu (⌘K) searches actions, lanes, tasks, repositories and pages. All shortcuts are listed under ⌘/. On Windows, Ctrl replaces ⌘.
- G followed by a letter opens a page: G H for Home, G T for Tasks, G R for Repositories, G S for Settings.
- While the window is in the background, a system notification tells you when an agent needs an answer, has finished a response, or when lanes start to overlap.
- Closing the window keeps Laneforge and its agents running in the menu bar or system tray. Quit Laneforge there ends them.

## Archive and delete

- Archive lane moves a lane's sessions out of the tree until Show archived is on.
- Delete lane… removes its sessions from Laneforge, the agent transcripts on disk and, with a checkbox on by default, its worktree and `lf/<name>` branch. Another checkbox, off by default, removes the other files the agent kept for those sessions, such as file history and task lists. A lane whose agent still works is deleted when it finishes; Cancel deletion keeps it.
- A repository's menu archives or deletes all its lanes after one confirmation.
- Deleted sessions are never imported again.

## Personalization

Choose light, dark or system appearance and an accent color.
