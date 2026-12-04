using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Settings.Endpoints.GetSettings;

internal sealed class GetSettingsQueryHandler(SettingsService settingsService) : IQueryHandler<GetSettingsQuery, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(GetSettingsQuery query, CancellationToken cancellationToken) =>
        await settingsService.GetAsync(cancellationToken);
}
