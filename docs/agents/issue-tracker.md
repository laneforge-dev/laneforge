# Issue tracker

Issues live in GitHub Issues of `laneforge-dev/laneforge`. Run `gh` from this checkout and check `gh repo view --json nameWithOwner` before the first write in a session. When a skill says "publish to the issue tracker", it means this repository.

Maintainers and agents need an issue for every change. External contributors may send small corrections directly as a pull request.

## Issue types

| Type | Use for |
|---|---|
| Epic | A topic with several sub-issues; contains no code itself |
| Feature | New or changed behavior |
| Bug | Behavior differs from what is expected |
| Task | Refactoring, performance, CI, documentation, maintenance |

## Issue structure

```md
## Problem

## Goal and scope

In scope:

Out of scope:

## Decisions

## Architecture and impact

- **Hooks in at:**
- **Also affected:**
- **Integration:**

## Acceptance criteria

- [ ] An observable result

## Verification

- **Tests to write:**
- **Checks to run:**
- **Manual verification:**
- **Benchmark:** required or not, and why
```

- A Bug also has `## Steps to reproduce` and `## Expected behavior` after `## Problem`. The bug form asks only for what a reporter knows; a maintainer adds the other sections during triage.
- An Epic has no `## Verification`. Its work packages are sub-issues.
- The title states the result, without a prefix.
- Write only what was decided or verified in the code. List open questions under `## Decisions`.

## Labels

Every issue has at least one `area:*` label and exactly one triage label.

| Area | Covers |
|---|---|
| `area:backend` | .NET modules, server and CLI |
| `area:ui` | React UI |
| `area:shell` | Tauri shell |
| `area:ci` | Workflows, scripts and tooling |
| `area:docs` | Documentation and templates |

| Triage | Meaning |
|---|---|
| `needs-triage` | A maintainer must evaluate it |
| `needs-info` | Waiting for the reporter |
| `ready-for-agent` | Fully specified; an agent can start |
| `ready-for-human` | Needs a human to implement it |
| `wontfix` | Will not be implemented |

An issue with an open question is never `ready-for-agent`. An issue is ready to start only when all its blockers are closed.

## Commands

- Create: `gh issue create --type Feature --title "..." --body-file <file> --label area:ui --label needs-triage`
- Relations: add `--parent <number>` and `--blocked-by <numbers>` when creating or editing. Use these native relations instead of text in the body.
- Read: `gh issue view <number> --json number,title,body,labels,comments`
- Close: comment with the resolution, then `gh issue close <number>`
