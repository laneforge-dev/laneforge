namespace Laneforge.App.Sessions.PendingInputs.Prune;

internal sealed class PendingInputPruneOptions
{
    public const string Section = "Laneforge:App:Sessions:PendingInputs";

    public const int MinBatchSize = 1;
    public const int MaxBatchSize = 10_000;

    public static readonly TimeSpan MinKeepResolved = TimeSpan.FromDays(1);
    public static readonly TimeSpan MaxKeepResolved = TimeSpan.FromDays(365);
    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    public TimeSpan KeepResolved { get; set; } = TimeSpan.FromDays(30);

    public int BatchSize { get; set; } = 500;
}
