# Issue Tracker: GitHub

Issues and specs live in GitHub Issues for `laneforge-dev/laneforge`. Use `gh` from this checkout and verify `gh repo view --json nameWithOwner` before the first write in a session.

## Operations

- Create: `gh issue create --title "..." --body "..."`
- Read: `gh issue view <number> --json number,title,body,labels,comments`
- List: `gh issue list --state open --json number,title,body,labels,comments`
- Comment: `gh issue comment <number> --body "..."`
- Label: `gh issue edit <number> --add-label "..."`
- Close: comment with the resolution, then `gh issue close <number>`

Use native GitHub sub-issues and blocking relationships when supported. Otherwise put `Part of #<parent>` and `Blocked by: #<number>` in the ticket body. A ticket is ready only when every blocker is closed.

When a skill says “publish to the issue tracker,” create an issue in `laneforge-dev/laneforge`. Never publish into `mattpocock/skills`.

Pull requests are not a triage request surface.
