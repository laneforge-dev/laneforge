using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks.Agent;

[ScopedService]
internal sealed class AgentTaskResolver(IAgentFactory agents, ObservedIngestion ingestion, ILaneforgeStore store)
{
    public async Task<AgentTaskContext> ResolveAsync(AgentCaller caller, CancellationToken cancellationToken)
    {
        var agent = agents.Get(new AgentId(caller.AgentId!));
        var session = await ingestion.FindForHookAsync(agent, caller.SessionId, cancellationToken)
                      ?? throw new TaskSessionUnknownException(caller.AgentId!, caller.SessionId!);
        var tasks = await store.LinkedToLaneAsync(session.LaneId, cancellationToken);
        return new AgentTaskContext(session, tasks.Count > 0 ? tasks[0] : null);
    }

    public async Task<AgentTaskContext> ResolveWithTaskAsync(AgentCaller caller, CancellationToken cancellationToken)
    {
        var context = await ResolveAsync(caller, cancellationToken);
        return context.Task is null ? throw new TaskLaneHasNoTaskException(context.Session.LaneId) : context;
    }
}
