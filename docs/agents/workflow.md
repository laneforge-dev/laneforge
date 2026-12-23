# Workflow and Git

## Change workflow

Use this sequence for every change in both Codex and Claude, including small fixes and follow-ups. Answer questions that need no change directly.

1. **Understand the architecture.** Before asking anything, read the affected code, the [glossary](glossary.md) and the docs for that area. Explain to the user how the area is built today: modules, responsibilities, data flow.
2. **Question rounds.** Discuss the request in depth with the user: goal, scope, behavior, edge cases, failure cases, alternatives. Give a recommendation with each question. Look up facts in the code; ask the user for decisions. Ask in rounds: one topic per round, at most four questions, each with the finding from the code, the options and a recommendation. Derive the next round from the answers, and end with a summary of all decisions. Continue until no decision is open. Never fill a gap with a silent assumption.
3. **Map the impact.** Show the user, with file paths:
   - where the change hooks in, and why there
   - what else is affected: callers, consumers, contracts, persistence, events, UI, tests, docs
   - how the new code is integrated: registration, wiring, data flow, migration, compatibility

   If this opens a new decision, return to step 2.
4. **One plan, one approval.** State the deliverable in one sentence, then the decisions, the impact map, the steps, the tests to write, the checks to run, and whether a [benchmark](benchmarks.md) is required and why. Wait for explicit approval. Answers in a question round are not approval.
5. **Record it in an issue.** Every change has a GitHub issue in the [issue structure](issue-tracker.md#issue-structure). Create it from the approved plan, or bring the existing issue into that structure.
6. **Implement in one go.** If a benchmark is required, measure the unchanged code first. Write the tests for changed behavior together with the code, and update the docs the change makes wrong. If the code contradicts the plan or the scope grows, stop, explain it and get the changed plan approved.
7. **Test and verify.** Run only targeted tests while working. At the end, meet every point of the [pull request gate](#pull-request-gate).
8. **Report.** State what changed, the result of every check and anything left open.

The depth of steps 1 to 3 follows the size of the change, but no step is skipped.

## Pull request gate

Create a pull request, drafts included, only when the user asks and all of this is true:

- Tests cover the changed behavior. A change without behavior, such as documentation, states why it needs none.
- The checks for every changed area passed on the final state of the code.
- The changed behavior was verified by hand in the running app, or by running the changed script or command.
- If a benchmark is required: before and after were measured, no target is newly missed and no value is more than 5% worse. An exception needs the user's approval and its reason in the pull request.
- Every acceptance criterion of the issue is met.
- The docs the change makes wrong are updated in the same pull request.
- The branch and every commit follow the naming rules under [Git](#git), including the issue number.
- The pull request links its issue and lists the checks that were run with their results.

If a check fails or cannot run, do not create the pull request. Tell the user what is missing and let them decide. Never mark an unrun check as passing.

Which tests a change needs is defined in [testing](testing.md#required-tests). Which checks belong to an area is listed in the root [AGENTS.md](../../AGENTS.md#checks).

## While working

- Read a file before changing it. Before changing a function or contract, find its callers and consumers.
- Build only what the plan contains. Name optional extras separately.
- During implementation, check with the user after 10 minutes without an edit.
- Stop after the same approach fails twice; do not try it a third time.
- Record a decision in the issue and, with its reason, in the document it affects. There are no separate decision records.

## Git

- Branches are named after their issue:
  - Sub-issue: `<parent>/<issue>-<short-name>`, for example `12/15-lane-filter`. `<parent>` is the topmost parent issue.
  - Issue without a parent: `<issue>-<short-name>`.
  - Rename a generated branch such as `claude/...` before the first push. Never rename the branch of an open pull request, because GitHub closes the pull request.
- Commits are named `type(scope): result (#issue)`. The issue number is required. If it is missing, add it before the first push.
- Preserve unrelated user changes in a dirty worktree.
- Before pushing, confirm that every other session working on the same branch or checkout is idle.
- After a merge, check the CI run on `main`. It is the first full run on Windows and macOS. Fix or revert a failure before the next merge.
- Never rewrite or discard user history without explicit approval.
