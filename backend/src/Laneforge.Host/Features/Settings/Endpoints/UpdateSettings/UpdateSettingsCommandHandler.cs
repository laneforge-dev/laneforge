using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Settings.Endpoints.UpdateSettings;

internal sealed class UpdateSettingsCommandHandler(SettingsService settingsService)
    : ICommandHandler<UpdateSettingsCommand, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(UpdateSettingsCommand command, CancellationToken cancellationToken)
    {
        var current = await settingsService.GetAsync(cancellationToken);
        return await settingsService.UpdateAsync(
            new SettingsContract(
                command.DefaultMode,
                command.ClaudePath,
                command.CodexPath,
                command.PreferredVendor ?? current.PreferredVendor,
                command.ConciseResponses ?? current.ConciseResponses,
                command.CompactCommandOutput ?? current.CompactCommandOutput,
                command.Editor ?? current.Editor,
                command.DiscoverSessions ?? current.DiscoverSessions),
            cancellationToken);
    }
}
