using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.UsageLimits.Get;
using Laneforge.App.Jobs;
using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.UsageLimits.Refresh;

internal sealed class RefreshUsageLimitsHandler(
    UsageLimitsState state,
    JobTrigger<UsageLimitsRefresher> trigger,
    UsageLimitsView view,
    IOptions<UsageLimitsOptions> options) : ICommandHandler<RefreshUsageLimitsCommand, GetUsageLimitsResponse>
{
    public async ValueTask<GetUsageLimitsResponse> Handle(RefreshUsageLimitsCommand command, CancellationToken cancellationToken)
    {
        var request = UsageLimitRefreshRequest.Create(command.AgentId is { } agentId ? new AgentId(agentId) : null);
        var wait = state.Refreshes.WaitAsync(request.Id, options.Value.ManualRefreshTimeout, cancellationToken);
        state.RequestRefresh(request);
        trigger.Request();
        await wait;
        return view.Read();
    }
}
