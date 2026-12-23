namespace Laneforge.Agents.Models.Events;

[EnumText]
public enum AgentCostSource
{
    [Text("reported")] Reported,
    [Text("estimated")] Estimated
}
