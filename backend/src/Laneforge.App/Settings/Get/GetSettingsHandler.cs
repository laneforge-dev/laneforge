using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Get;

internal sealed class GetSettingsHandler(ISettings<GeneralSettings> general, SettingsViews views)
    : IQueryHandler<GetSettingsQuery, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(GetSettingsQuery query, CancellationToken cancellationToken) =>
        await views.ToContractAsync(general.Current, cancellationToken);
}
