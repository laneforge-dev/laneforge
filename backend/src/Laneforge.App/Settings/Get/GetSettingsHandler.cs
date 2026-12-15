using Laneforge.App.Settings.Mapping;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Get;

internal sealed class GetSettingsHandler(ISettings<GeneralSettings> general, SettingsMapping mapping)
    : IQueryHandler<GetSettingsQuery, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(GetSettingsQuery query, CancellationToken cancellationToken) =>
        await mapping.ToContractAsync(general.Current, cancellationToken);
}
