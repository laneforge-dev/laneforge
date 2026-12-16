using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;

namespace Laneforge.Cli.Commands.Agents.Models;

internal sealed record AgentOutput(
    string Id,
    string Name,
    string State,
    string? Version,
    string? Account,
    string? ExecutablePath,
    string Message,
    IReadOnlyList<string> Warnings)
{
    public static AgentOutput From(AgentDescriptor agent, AgentReadiness readiness) => new(
        agent.Id.Value,
        agent.DisplayName,
        readiness.State.ToText(),
        readiness.Version,
        readiness.Login?.Account,
        readiness.ExecutablePath,
        readiness.Message.Text,
        [.. readiness.Warnings.Select(warning => warning.Message.Text)]);
}
