namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitReading(UsageLimitState State, string? Plan, IReadOnlyList<UsageLimitWindow> Windows, UsageLimitCredits? Credits, bool LimitReached, DisplayText? Message)
{
    public static UsageLimitReading Failed(UsageLimitState state, DisplayText message) => new(state, null, [], null, false, message);

    public static bool StillReached(bool reached, IEnumerable<UsageLimitWindow> ended, IEnumerable<UsageLimitWindow> remaining) =>
        reached && (!ended.Any(window => window.IsExhausted) || remaining.Any(window => window.IsExhausted));

    public UsageLimitReading MergeUpdate(UsageLimitReading update)
    {
        var replaced = Windows.Where(window => update.Windows.Any(updated => updated.Replaces(window))).ToList();
        var kept = Windows.Where(window => !update.Windows.Any(updated => updated.Replaces(window))).ToList();
        return this with
        {
            State = UsageLimitState.Available,
            Plan = update.Plan ?? Plan,
            Windows = [.. kept, .. update.Windows],
            Credits = update.Credits ?? Credits,
            LimitReached = update.LimitReached || StillReached(LimitReached, replaced, kept),
            Message = null
        };
    }

    public UsageLimitReading ObservedBy(DateTimeOffset observedAt, UsageLimitSource source)
    {
        if (Windows.All(window => window.ObservedAt is not null))
        {
            return this;
        }

        return this with { Windows = [.. Windows.Select(window => window.ObservedBy(observedAt, source))] };
    }

    public DateTimeOffset? NextResetAfter(DateTimeOffset now)
    {
        DateTimeOffset? next = null;
        foreach (var window in Windows)
        {
            if (window.ResetsAt is { } resetsAt && resetsAt > now && (next is null || resetsAt < next))
            {
                next = resetsAt;
            }
        }

        return next;
    }

    public bool HasResetWindow(DateTimeOffset now) => Windows.Any(window => window.HasResetBy(now));

    public DateTimeOffset? OldestObservation(DateTimeOffset? fallback)
    {
        DateTimeOffset? oldest = null;
        foreach (var window in Windows)
        {
            if ((window.ObservedAt ?? fallback) is { } observedAt && (oldest is null || observedAt < oldest))
            {
                oldest = observedAt;
            }
        }

        return oldest;
    }

    public UsageLimitReading ReconcileWith(UsageLimitReading? previous, DateTimeOffset now)
    {
        if (previous is null)
        {
            return this;
        }

        List<UsageLimitWindow>? windows = null;
        for (var index = 0; index < Windows.Count; index++)
        {
            var window = Windows[index];
            if (previous.Find(window) is not { } known)
            {
                continue;
            }

            var reconciled = window.ReconcileWith(known, now);
            if (reconciled != window)
            {
                windows ??= [.. Windows];
                windows[index] = reconciled;
            }
        }

        return windows is null ? this : this with { Windows = windows };
    }

    private UsageLimitWindow? Find(UsageLimitWindow window)
    {
        UsageLimitWindow? sameKind = null;
        foreach (var candidate in Windows)
        {
            if (string.Equals(candidate.Id, window.Id, StringComparison.Ordinal))
            {
                return candidate;
            }

            if (sameKind is null && window.Replaces(candidate))
            {
                sameKind = candidate;
            }
        }

        return sameKind;
    }
}
