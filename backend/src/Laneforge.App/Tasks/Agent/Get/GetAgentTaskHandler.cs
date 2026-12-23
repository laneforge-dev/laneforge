using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Get;

internal sealed class GetAgentTaskHandler(AgentTaskResolver resolver, TaskViews views) : IQueryHandler<GetAgentTaskQuery, TaskContract>
{
    public async ValueTask<TaskContract> Handle(GetAgentTaskQuery query, CancellationToken cancellationToken)
    {
        var context = await resolver.ResolveWithTaskAsync(query.Caller, cancellationToken);
        return await views.ToContractAsync(context.Task!, cancellationToken);
    }
}
