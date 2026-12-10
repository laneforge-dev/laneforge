namespace Laneforge.Core.Store.Models;

internal enum AgentSessionStatus
{
    Starting,
    Running,
    Idle,
    Stopped,
    Failed,
    Resumable
}
