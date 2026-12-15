using Laneforge.App.Settings.Mapping;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Costs.Insights.Apply;

internal sealed class ApplyCostInsightHandler(ISettings<GeneralSettings> general, SettingsMapping mapping)
    : ICommandHandler<ApplyCostInsightCommand, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(ApplyCostInsightCommand command, CancellationToken cancellationToken)
    {
        var current = general.Current;
        var updated = CostInsightSettings.For(command.Kind) switch
        {
            CostInsightSettingContract.ConciseResponses => current with { ConciseResponses = true },
            CostInsightSettingContract.CompactCommandOutput => current with { CompactCommandOutput = true },
            _ => throw new CostInsightNotApplicableException(command.Kind)
        };
        if (updated != current)
        {
            await general.SaveAsync(updated, cancellationToken);
        }

        return await mapping.ToContractAsync(updated, cancellationToken);
    }
}
