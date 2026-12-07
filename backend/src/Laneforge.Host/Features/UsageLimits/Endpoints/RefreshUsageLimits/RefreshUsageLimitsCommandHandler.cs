using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.UsageLimits.Services;

namespace Laneforge.Host.Features.UsageLimits.Endpoints.RefreshUsageLimits;

internal sealed class RefreshUsageLimitsCommandHandler(UsageLimitsService usageLimits)
    : ICommandHandler<RefreshUsageLimitsCommand, GetUsageLimitsResponse>
{
    public async ValueTask<GetUsageLimitsResponse> Handle(RefreshUsageLimitsCommand command, CancellationToken cancellationToken)
    {
        var providers = command.Provider is { } provider ? [provider.ToVendor()] : UsageLimitsCache.Providers;
        foreach (var vendor in providers)
        {
            await usageLimits.RefreshAsync(vendor, manual: true, cancellationToken);
        }

        return new GetUsageLimitsResponse(await usageLimits.GetAllAsync(cancellationToken));
    }
}
