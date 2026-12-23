using Laneforge.Contracts.Costs.Responses;
using Mediator;

namespace Laneforge.App.Costs.UsageLimits.Refresh;

public sealed record RefreshUsageLimitsCommand(string? AgentId) : ICommand<GetUsageLimitsResponse>;
