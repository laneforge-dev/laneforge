namespace Laneforge.Agents.Models.UsageLimits;

[EnumText]
public enum UsageLimitSource
{
    [Text("session")] Session,
    [Text("probe")] Probe
}
