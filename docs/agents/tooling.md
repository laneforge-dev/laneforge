# Tooling and Skills

## RTK

- Prefix every external program with `rtk`, including commands inside loops, pipelines, command substitutions and `&&` chains.
- Shell builtins such as `cd`, `echo`, `printf` and `test` do not need the prefix.
- Use `rtk bypass <command>` only when filtered output is empty despite expected output, contradicts the exit code or is garbled.
- The hook in `.claude/hooks/require-rtk.mjs` enforces this rule for Claude Code.
- For a heredoc commit message, use `-m "$(rtk cat <<'EOF' ... EOF)"`.

RTK output is condensed but complete. Batch related commands into one tool call. If output is truncated, follow the recovery path printed by RTK.

Optional large-file helpers:

- `rtk bulk-read --question "..." <paths...>`
- `rtk code-write --spec "..." --reference <file> --target <file>`

## Restricted sandboxes

Parallel MSBuild workers require process IPC that restricted sandboxes may block. Run the normal backend build outside the sandbox. If escalation is unavailable, add `--maxcpucount:1`; do not change repository build settings to compensate for the sandbox.

## Skills

- Before task work, read each explicitly named skill and each configured skill whose description directly matches the task.
- Use the Matt Pocock workflow in `workflow.md` for feature planning, tickets, TDD and architecture review.
- Backend and desktop skill requirements are listed in their scoped guidance.
