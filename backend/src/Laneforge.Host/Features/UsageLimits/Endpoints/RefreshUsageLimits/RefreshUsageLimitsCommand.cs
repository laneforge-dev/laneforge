using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;

namespace Laneforge.Host.Features.UsageLimits.Endpoints.RefreshUsageLimits;

internal sealed record RefreshUsageLimitsCommand(AgentVendorContract? Provider) : ICommand<GetUsageLimitsResponse>;
