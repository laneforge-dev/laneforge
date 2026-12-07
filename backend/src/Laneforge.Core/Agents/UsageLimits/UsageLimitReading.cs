namespace Laneforge.Core.Agents.UsageLimits;

internal sealed record UsageLimitReading(
    UsageLimitState State,
    string? Plan,
    IReadOnlyList<UsageLimitWindow> Windows,
    UsageLimitCredits? Credits,
    bool LimitReached,
    string? Message)
{
    public static UsageLimitReading Failed(UsageLimitState state, string message) =>
        new(state, null, [], null, false, message);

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
