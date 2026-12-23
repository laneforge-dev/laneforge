# Tooling and skills

## RTK

- Prefix every external program with `rtk`, also inside loops, pipelines, command substitutions and `&&` chains. Shell builtins such as `cd`, `echo`, `printf` and `test` need no prefix.
- `.claude/hooks/require-rtk.mjs` enforces this for Claude Code.
- RTK output is condensed but complete. If it is truncated, follow the recovery path RTK prints.
- Use `rtk bypass <command>` only when the output is empty against expectation, contradicts the exit code or is garbled.
- For a heredoc commit message, use `-m "$(rtk cat <<'EOF' ... EOF)"`.
- For large files: `rtk bulk-read --question "..." <paths...>` and `rtk code-write --spec "..." --reference <file> --target <file>`.

## Restricted sandboxes

Parallel MSBuild workers need process communication that a sandbox may block. Run the backend build outside the sandbox. If that is not possible, add `--maxcpucount:1`; never change repository build settings for a sandbox.

## pnpm

The version is not pinned. Use the latest one, as CI does; `scripts/update-pnpm.sh` and `scripts/update-pnpm.ps1` update it.

## Skills

Read every skill the user names and every installed skill whose description matches the task. The [change workflow](workflow.md#change-workflow) stays in charge: a skill never replaces its question rounds, approval or gate.

| Task | Skill |
|---|---|
| Run .NET tests | `dotnet-test:run-tests` |
| Write .NET tests | `dotnet-test:code-testing` |
| Refactor C# | `dotnet:csharp-refactoring` |
| Diagnose a build failure | the matching `dotnet-msbuild:*` skill |
| Analyze backend performance | `dotnet-diag:analyzing-dotnet-performance` |
| Screens and design decisions | `apple-design`, if installed |
| UI component implementation | `frontend-design`, if installed |
