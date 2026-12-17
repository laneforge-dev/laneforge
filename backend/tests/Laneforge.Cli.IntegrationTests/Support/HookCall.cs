using Laneforge.Agents.Models.Hooks;

namespace Laneforge.Cli.IntegrationTests.Support;

internal sealed record HookCall(string Agent, AgentHookKind Kind, string Payload);
