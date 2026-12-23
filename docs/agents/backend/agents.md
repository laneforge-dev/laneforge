# Agents module

## Purpose

`Laneforge.Agents` hides each agent CLI behind `IAgent`, so that adding an agent changes as little as possible outside its folder.

## Structure

`IAgentFactory` lists the agents and resolves one by `AgentId`. `IAgent` has a descriptor and ten parts:

| Part | Responsibility |
|---|---|
| `Installation` | Readiness: executable, version, sign-in, plugin |
| `Sessions` | Start, resume and fork a session process |
| `ObservedSessions` | Find and read logs of sessions started elsewhere |
| `LiveSessions` | Deliver messages to a running terminal session |
| `UsageLimits` | Account limits |
| `Launcher` | Start the CLI in the user's terminal |
| `Hooks` | Describe, parse and answer plugin hooks |
| `Attachments` | How a file reaches the agent |
| `Transcripts` | Files on disk that belong to a session |
| `Models` | Selectable models and efforts |

`Claude/` and `Codex/` hold one folder per part, `Models` in `Catalog/`. `Common/` holds shared code.

## Rules

- **No agent names outside an agent's folder.** The only exception is `McpCommand` in the CLI. Other code takes ids from data and reads differences from `AgentDescriptor`: `LiveMode`, `CanForkActiveSession`, `HasUsageLimits`. Agent folders never use each other.
- **Agents stores no settings.** App passes `AgentSettings` on every call.
- **Hooks are stateless.** They parse and format; waiting and deciding happens in App. An unused kind throws `AgentHookUnsupportedException`.
- **Agent output is a hierarchy of `AgentEvent` records.** Vendor formats never leave the module.
- **Parsing is on the hot path.** Parsers take `ReadOnlySpan<byte>`, a session state and a reusable event list. Unknown Codex methods are dropped before anything is allocated. Observed logs are read in pooled chunks with the parser state in the cursor.

### Readiness

The check runs in order: executable, minimum version, sign-in, plugin. Only `NotReady` blocks work; `Warning` and `CheckFailed` stay usable. A problem with the Codex daemon is one warning, because managed sessions still work without it.

### Live mode

| Mode | Agent | Meaning |
|---|---|---|
| Exclusive | Claude Code | One process owns a session. Laneforge reaches it only through hooks and must take it over to write to it directly |
| Shared | Codex | Several clients attach to one session through the app-server daemon |

`CodexConnector` chooses the transport: the daemon when it is enabled and usable, else an own `codex app-server` over stdio. A caller that needs the daemon gets an error instead.

### Model catalog

App caches the models of an agent for 24 hours per agent and settings. A failed refresh keeps the previous list, and an unavailable catalog is not cached.

### Plugins

Both plugins in `plugins/` declare the hooks and an MCP server, and both call `laneforge-cli`. A plugin works in every session of the agent, also in terminal sessions; a server injected per process would only reach managed ones. The response to `session-start` tells the agent about the [MCP tools](cli.md#mcp-tools).

Raise the plugin version when its hooks or MCP declaration change. Codex users must trust changed hooks again.

## Extending

### Adding an agent

1. Create one folder next to `Claude/` and `Codex/`.
2. Add `<Agent>Agent : IAgent` with `[SingletonService(typeof(IAgent))]` and a static `Id`.
3. Implement all ten parts. Express missing abilities through the descriptor.
4. Add options with a validator, bind them in `AddAgents`, and add a plugin in `plugins/`.
5. Keep upstream schemas in `.agent-schemas/<vendor>/<version>/` and test fixtures in `Laneforge.Testing/Fixtures`.

Also affected: `McpCommand`, the installers `install.sh` and `install.ps1`, the price table in [costs](costs.md), agent icons in the UI, and the fakes of the real E2E tests.

### Adding an agent event

1. Add the record and one `[JsonDerivedType]` line on `AgentEvent`.
2. Emit it in the parsers for managed and observed sessions of each agent.
3. Handle it in `AgentEventApplier` if it changes state.
4. Mirror it in Contracts and `Mapper`, then render it in the UI timeline.
