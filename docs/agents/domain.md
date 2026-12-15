# Domain Documentation

Laneforge uses a single domain context.

Before exploring code, read `GLOSSARY.md` when present and relevant ADRs under `docs/adr/`. Missing files are normal; proceed silently. Domain-modeling skills create them only when terminology or durable decisions need recording.

Use glossary terms consistently in code, tests, specs and tickets. If a proposal contradicts an ADR, identify the ADR and explain why the decision should be reopened.

## Workspace terms

- **Main lane**: the repository's own checkout, one per repository. Read-only for lane git actions, archive and deletion.
- **Branch lane**: a lane with its own branch (`lf/<name>` by default) and worktree.
- **Lane status**: `Publishing` (worktree staged, not yet visible), `Ready`, `Deleting`, `Deleted`.
- **Lane deletion**: requested `Now` or `WhenIdle`. It waits (`Waiting`) until the lane's runs are idle and quiet, is then decided (`Deleting`, no longer cancellable) and finished forward.
- **Resolve with agent**: a conflicting pull or update from base changes nothing and returns the conflicted files with a prompt the UI hands to an agent.
