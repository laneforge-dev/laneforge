namespace Laneforge.Agents.Models.Events;

[Flags]
public enum AgentMediaSources
{
    None = 0,
    Tool = 1,
    Generated = 2,
    Written = 4,
    Mentioned = 8,
    Sent = 16
}
