namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitReading(UsageLimitState State, string? Plan, IReadOnlyList<UsageLimitWindow> Windows, UsageLimitCredits? Credits, bool LimitReached, DisplayText? Message)
{
    public static UsageLimitReading Failed(UsageLimitState state, DisplayText message) => new(state, null, [], null, false, message);

    public UsageLimitReading MergeUpdate(UsageLimitReading update)
    {
        var updatedIds = update.Windows.Select(window => window.Id).ToHashSet(StringComparer.Ordinal);
        return this with
        {
            State = UsageLimitState.Available,
            Plan = update.Plan ?? Plan,
            Windows = [.. Windows.Where(window => !updatedIds.Contains(window.Id)), .. update.Windows],
            Credits = update.Credits ?? Credits,
            LimitReached = LimitReached || update.LimitReached,
            Message = null
        };
    }
}
