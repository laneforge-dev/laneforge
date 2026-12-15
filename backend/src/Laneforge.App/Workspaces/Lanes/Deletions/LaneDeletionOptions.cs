namespace Laneforge.App.Workspaces.Lanes.Deletions;

internal sealed class LaneDeletionOptions
{
    public const string Section = "Laneforge:App:LaneDeletions";

    public static readonly TimeSpan MinCheckInterval = TimeSpan.FromMilliseconds(10);
    public static readonly TimeSpan MaxInterval = TimeSpan.FromHours(1);

    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan QuietWindow { get; set; } = TimeSpan.FromMinutes(2);
}
