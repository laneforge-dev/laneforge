using Laneforge.App.Sessions.Models;
using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Agent;

internal sealed record AgentTaskContext(AgentSessionRecord Session, TaskItemRecord? Task);
