using Laneforge.Agents.Abstraction;
using Laneforge.App.Jobs;
using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.UsageLimits.Get;

internal sealed class GetUsageLimitsHandler(
    UsageLimitsView view,
    UsageLimitsState state,
    IAgentFactory agents,
    JobTrigger<UsageLimitsRefresher> trigger,
    IOptions<UsageLimitsOptions> options,
    TimeProvider time) : IQueryHandler<GetUsageLimitsQuery, GetUsageLimitsResponse>
{
    public ValueTask<GetUsageLimitsResponse> Handle(GetUsageLimitsQuery query, CancellationToken cancellationToken)
    {
        if (options.Value.Enabled && AnyDue(time.GetUtcNow()))
        {
            trigger.Request();
        }

        return ValueTask.FromResult(view.Read());
    }

    private bool AnyDue(DateTimeOffset now)
    {
        var all = agents.All;
        for (var index = 0; index < all.Count; index++)
        {
            var descriptor = all[index].Descriptor;
            if (descriptor.HasUsageLimits && state.Get(descriptor.Id).IsDue(now))
            {
                return true;
            }
        }

        return false;
    }
}
