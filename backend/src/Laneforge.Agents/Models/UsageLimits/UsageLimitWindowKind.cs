namespace Laneforge.Agents.Models.UsageLimits;

[EnumText]
public enum UsageLimitWindowKind
{
    [Text("session")] Session,
    [Text("weekly")] Weekly,
    [Text("weekly-model")] WeeklyModel,
    [Text("other")] Other
}
