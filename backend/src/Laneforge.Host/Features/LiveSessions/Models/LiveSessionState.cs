namespace Laneforge.Host.Features.LiveSessions.Models;

internal sealed class LiveSessionState
{
    public Lock Gate { get; } = new();

    public bool Connected { get; set; }

    public List<QueuedLiveMessage> Messages { get; } = [];

    public TaskCompletionSource? Waiter { get; set; }
}
