# CLI

## Purpose

`laneforge-cli` connects agents to the running app: plugin hooks, the terminal launcher and the MCP server. The commands for people (`agents`, `radar`, `hooks`) are secondary.

## Structure

| Start path | Registers | Why |
|---|---|---|
| `hook` | Common, Agents, live connection | Runs on every agent event and blocks the agent |
| `launch` | The same | Wraps the agent in the user's terminal |
| Everything else | All modules, through ConsoleAppFramework | |

Keep App, Git and SQLite out of the `hook` path.

The CLI replaces `ILiveApp` with `RemoteLiveApp`, which calls the host over HTTP. `LiveHostConnection` finds port and token in the discovery file and reads it again only after a failed call.

## Rules

- Exit codes are in `CommandExitCodes`: 1 failed, 2 invalid, 3 unavailable, 64 usage. `hook` returns 2 only when a waiting hook receives a message, because agents read it as blocking. `radar` returns 2 when it finds overlaps.
- The CLI never migrates the database. It asks the user to start the app.
- Texts come from the embedded `locales/en/*.json`, like in the UI.
- Commands for one agent take its id as an argument and resolve it through `IAgentFactory`.

## Hooks

Plugins call `laneforge-cli hook <agent-id> <hook-kind>`. The CLI forwards the payload to `/api/hooks/{agentId}/{hookKind}`, and the launcher reports to `/api/live/{agentId}/launcher`. Hook kinds are agent-neutral and listed in `AgentHookKind`.

`LANEFORGE_HOOK_WAIT_SECONDS` limits how long a waiting hook stays open.

## MCP tools

Both plugins run `laneforge-cli mcp <agent-id>` over stdio.

| Tool | Does |
|---|---|
| `share_file` | Hands a file or image to the user |
| `task_read` | Reads the task of the lane |
| `task_check_item` | Ticks a checklist item |
| `task_update` | Replaces title or description, with the revision |
| `task_create` | Creates a task in the backlog |
| `task_attach` | Attaches a file from the worktree |

- The CLI passes on one session id: from the call metadata, which Codex sends, else from `CLAUDE_CODE_SESSION_ID`, which Claude Code sets. The host decides. An unknown session gets a tool error, never a guess from the process tree.
- `share_file` is annotated read-only and closed-world, so agents do not ask for approval.
- The tools exist when the plugin is installed. There is no separate switch.

## Extending

**New command**

1. Add a class in `Commands/<Command>/` with `[RegisterCommands]`, `[Command]` and `///` help texts.
2. Support `--json` when it prints data: add a model in `Models/`, register it in `CliJsonContext` and add its printer. Without the registration it fails only in the published binary.
3. Test it through `CliHarness`.

**New MCP tool**

1. Add it to the tool list and dispatch of `McpServer`. For a task tool that is `TaskToolNames` in the Agents module, `TaskToolDefinitions`, `TaskTools` and `AgentTaskClient`.
2. Add an endpoint with `RequireClient(ClientKind.Cli)` and resolve the caller in App, not in the CLI.
3. Annotate correctly whether it changes anything.
4. Announce it in the context of the `session-start` hook.
5. Raise the version of both plugins when their declaration changes.

Also affected: [tasks](tasks.md#agents) for rules about what agents may do, tests in Server and CLI.
