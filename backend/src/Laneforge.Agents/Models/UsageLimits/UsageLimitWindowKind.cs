namespace Laneforge.Agents.Models.UsageLimits;

[EnumText]
public enum UsageLimitWindowKind
{
    [Text("session")] Session,
    [Text("weekly")] Weekly,
    [Text("weekly-model")] WeeklyModel,
    [Text("extra-usage")] ExtraUsage,
    [Text("spend")] Spend,
    [Text("other")] Other
}
