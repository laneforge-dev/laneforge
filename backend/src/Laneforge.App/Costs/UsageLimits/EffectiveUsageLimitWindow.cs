using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed record EffectiveUsageLimitWindow(UsageLimitWindow Window, UsageLimitWindowStatus Status)
{
    public static EffectiveUsageLimitWindow Of(UsageLimitWindow window, DateTimeOffset? fallbackObservedAt, DateTimeOffset now, TimeSpan staleAfter)
    {
        var observedAt = window.ObservedAt ?? fallbackObservedAt;
        if (window.HasResetBy(now))
        {
            return new EffectiveUsageLimitWindow(window with { UsedPercent = 0, ResetsAt = null, ObservedAt = observedAt }, UsageLimitWindowStatus.Reset);
        }

        var fresh = observedAt is { } at && now - at <= staleAfter;
        return new EffectiveUsageLimitWindow(window with { ObservedAt = observedAt }, fresh ? UsageLimitWindowStatus.Current : UsageLimitWindowStatus.Stale);
    }

    public static bool IsReached(UsageLimitReading reading, IReadOnlyList<EffectiveUsageLimitWindow> windows)
    {
        var ended = new List<UsageLimitWindow>();
        var remaining = new List<UsageLimitWindow>();
        for (var index = 0; index < windows.Count; index++)
        {
            (windows[index].Status == UsageLimitWindowStatus.Reset ? ended : remaining).Add(reading.Windows[index]);
        }

        return UsageLimitReading.StillReached(reading.LimitReached, ended, remaining);
    }
}
