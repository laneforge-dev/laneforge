using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitWindow(string Id, UsageLimitWindowKind Kind, string? Scope, double UsedPercent, DateTimeOffset? ResetsAt, int? WindowMinutes)
{
    [JsonIgnore]
    public string Label => UsageLimitLabels.Of(this);
}
