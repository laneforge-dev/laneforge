namespace Laneforge.App.Live.Handoff;

internal sealed class TerminalLease
{
    public required Guid LaunchId { get; set; }

    public required int Pid { get; set; }

    public DateTimeOffset LastSeen { get; set; }

    public DateTimeOffset? TakeoverUntil { get; set; }

    public TerminalOwnership Ownership { get; set; }
}
