namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum AgentSessionKindContract
{
    [Text("managed")] Managed,
    [Text("observed")] Observed
}
