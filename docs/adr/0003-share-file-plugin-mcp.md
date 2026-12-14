# share_file as a plugin MCP server

Status: accepted (#67)

## Context

Neither the Claude Code CLI nor Codex has a tool to hand a file to the user. Laneforge already ships plugins for both agents whose hooks call `laneforge-cli`, which finds the host through the **Discovery file**. Per-process injection of an MCP server would only cover managed sessions.

## Decision

- Both Laneforge plugins declare an MCP stdio server in `.mcp.json` that runs `laneforge-cli mcp claude|codex`. Claude uses `${CLAUDE_PLUGIN_ROOT}/bin/laneforge-cli`; Codex uses `./bin/laneforge-cli` with `cwd: "."` because it does not substitute a plugin root.
- Plugin hooks call `laneforge-cli hook <agent-id> <hook-kind>`. The CLI resolves the agent through `IAgentFactory`; the agent-neutral `share-file` kind is parsed and formatted by the shared hook implementation.
- The server exposes one tool, `share_file({path, caption?})`, annotated read-only, non-destructive and closed-world. The kind (image or file) is detected from the file.
- Session identity:
  - Codex: `_meta.threadId` of the tool call.
  - Claude: a `PreToolUse` hook records `tool_use_id → session_id` on the host and returns `allow`; the MCP call carries `_meta["claudecode/toolUseId"]`. Fallbacks: `CLAUDE_CODE_SESSION_ID`, then the parent process id.
  - The CLI forwards every identifier it has; the host decides.
- Approval comes from the MCP annotations and agent policy. `share-file` has no Claude `PreToolUse` binding; its payload is handled through the agent-neutral hook kind.
- The host response to the `session-start` hook adds `additionalContext` telling the agent to use `share_file` for deliverables.
- On or off follows the plugin being installed.

## Consequences

- Works in managed and observed sessions.
- Plugin versions must be bumped when the MCP declaration or hooks change; Codex hook changes need trust again.
