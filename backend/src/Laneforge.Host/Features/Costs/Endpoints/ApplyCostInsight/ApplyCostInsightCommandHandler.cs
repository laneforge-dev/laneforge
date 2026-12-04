using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Host.Features.Costs.Exceptions;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Costs.Endpoints.ApplyCostInsight;

internal sealed class ApplyCostInsightCommandHandler(SettingsService settingsService)
    : ICommandHandler<ApplyCostInsightCommand, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(ApplyCostInsightCommand command, CancellationToken cancellationToken) =>
        CostInsightSettings.For(command.Kind) switch
        {
            CostInsightSetting.ConciseResponses => await settingsService.UpdateAgentDefaultsAsync(true, null, cancellationToken),
            CostInsightSetting.CompactCommandOutput => await settingsService.UpdateAgentDefaultsAsync(null, true, cancellationToken),
            _ => throw new CostInsightNotApplicableException(command.Kind)
        };
}
