using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[EnumText]
internal enum AgentSessionStatus
{
    [Text("starting")]
    Starting,
    [Text("running")]
    Running,
    [Text("idle")]
    Idle,
    [Text("stopped")]
    Stopped,
    [Text("failed")]
    Failed,
    [Text("resumable")]
    Resumable
}
