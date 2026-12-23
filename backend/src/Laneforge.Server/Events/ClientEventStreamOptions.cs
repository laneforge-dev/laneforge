namespace Laneforge.Server.Events;

internal sealed class ClientEventStreamOptions
{
    public const string Section = "Laneforge:Server:Events";

    public static readonly TimeSpan MinHeartbeat = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxHeartbeat = TimeSpan.FromMinutes(5);

    public TimeSpan Heartbeat { get; set; } = TimeSpan.FromSeconds(15);

    public TimeSpan FollowUpDelay { get; set; } = TimeSpan.FromMilliseconds(100);
}
