namespace Laneforge.Contracts.Features.Agents.Models;

[EnumText]
public enum AgentSessionKindContract
{
    [Text("managed")] Managed,
    [Text("observed")] Observed
}
