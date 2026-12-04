namespace Laneforge.Host.Features.LiveSessions.Options;

[Option]
internal sealed class LiveSessionOptions
{
    public string DiscoveryFilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "hook.json");

    public TimeSpan PendingInputTimeout { get; set; } = TimeSpan.FromMinutes(9);

    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(50);
}
