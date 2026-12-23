using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitWindow(
    string Id,
    UsageLimitWindowKind Kind,
    string? Scope,
    double UsedPercent,
    DateTimeOffset? ResetsAt,
    int? WindowMinutes,
    DateTimeOffset? ObservedAt = null,
    UsageLimitSource? Source = null)
{
    private static readonly TimeSpan ResetTolerance = TimeSpan.FromMinutes(5);

    [JsonIgnore]
    public string Label => UsageLimitLabels.Of(this);

    [JsonIgnore]
    public bool IsExhausted => UsedPercent >= 100;

    public bool IsRunning(DateTimeOffset now) => ResetsAt is { } resetsAt && resetsAt > now;

    public bool HasResetBy(DateTimeOffset now) => ResetsAt is { } resetsAt && resetsAt <= now;

    public UsageLimitWindow ObservedBy(DateTimeOffset observedAt, UsageLimitSource source) =>
        ObservedAt is null ? this with { ObservedAt = observedAt, Source = source } : this;

    public bool Replaces(UsageLimitWindow other) =>
        string.Equals(Id, other.Id, StringComparison.Ordinal)
        || (Kind is UsageLimitWindowKind.Session or UsageLimitWindowKind.Weekly && Kind == other.Kind);

    public UsageLimitWindow ReconcileWith(UsageLimitWindow known, DateTimeOffset now)
    {
        if (!known.IsRunning(now))
        {
            return this;
        }

        if (IsSameRunAs(known))
        {
            return UsedPercent >= known.UsedPercent ? this : this with { UsedPercent = known.UsedPercent };
        }

        if (!HasUsage && known.HasUsage)
        {
            return Confirming(known);
        }

        if (HasUsage && !known.HasUsage)
        {
            return this;
        }

        return EndsBefore(known) ? Confirming(known) : this;
    }

    private UsageLimitWindow Confirming(UsageLimitWindow known) =>
        known with { Id = Id, ObservedAt = ObservedAt ?? known.ObservedAt, Source = Source ?? known.Source };

    private bool HasUsage => UsedPercent > 0;

    private bool IsSameRunAs(UsageLimitWindow other) =>
        ResetsAt is { } resetsAt && other.ResetsAt is { } otherResetsAt && (resetsAt - otherResetsAt).Duration() <= ResetTolerance;

    private bool EndsBefore(UsageLimitWindow other) =>
        ResetsAt is { } resetsAt && other.ResetsAt is { } otherResetsAt && resetsAt < otherResetsAt - ResetTolerance;
}
