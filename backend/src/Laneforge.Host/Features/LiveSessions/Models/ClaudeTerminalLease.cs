namespace Laneforge.Host.Features.LiveSessions.Models;

internal sealed class ClaudeTerminalLease(Guid launchId, int pid, DateTimeOffset now)
{
    public SemaphoreSlim Gate { get; } = new(1, 1);

    public Guid LaunchId { get; set; } = launchId;

    public int Pid { get; set; } = pid;

    public DateTimeOffset LastSeen { get; set; } = now;

    public DateTimeOffset? TakeoverUntil { get; set; }

    public ClaudeTerminalOwnership State { get; set; }
}
