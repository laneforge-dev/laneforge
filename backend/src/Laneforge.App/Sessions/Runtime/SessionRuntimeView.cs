using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Runtime;

internal sealed record SessionRuntimeView(bool IsLive, bool IsConnected, IReadOnlyList<QueuedAgentMessageContract> QueuedMessages)
{
    public static SessionRuntimeView Idle { get; } = new(false, false, []);
}
