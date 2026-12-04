using Laneforge.Contracts.Features.LiveSessions;

namespace Laneforge.Host.Features.LiveSessions.Options;

[Option]
internal sealed class LiveSessionOptions
{
    public string DiscoveryFilePath { get; set; } = DiscoveryFile.ResolvePath();

    public TimeSpan PendingInputTimeout { get; set; } = TimeSpan.FromMinutes(9);

    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(50);
}
