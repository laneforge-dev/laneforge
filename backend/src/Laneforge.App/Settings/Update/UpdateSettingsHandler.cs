using Laneforge.Agents.Models.Identity;
using Laneforge.App.Settings.Mapping;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Update;

internal sealed class UpdateSettingsHandler(
    ISettings<GeneralSettings> general,
    ISettings<AgentsSettings> agents,
    SettingsMapping mapping) : ICommandHandler<UpdateSettingsCommand, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(UpdateSettingsCommand command, CancellationToken cancellationToken)
    {
        var currentAgents = agents.Current;
        var nextAgents = currentAgents;
        foreach (var path in command.Agents ?? [])
        {
            nextAgents = nextAgents.WithExecutablePath(new AgentId(path.AgentId), Normalize(path.ExecutablePath));
        }

        if (!ReferenceEquals(nextAgents, currentAgents))
        {
            await agents.SaveAsync(nextAgents, cancellationToken);
        }

        var currentGeneral = general.Current;
        var nextGeneral = currentGeneral with
        {
            DefaultMode = command.DefaultMode,
            PreferredAgent = command.PreferredAgent ?? currentGeneral.PreferredAgent,
            ConciseResponses = command.ConciseResponses ?? currentGeneral.ConciseResponses,
            CompactCommandOutput = command.CompactCommandOutput ?? currentGeneral.CompactCommandOutput,
            Editor = command.Editor is null ? currentGeneral.Editor : Normalize(command.Editor),
            DiscoverSessions = command.DiscoverSessions ?? currentGeneral.DiscoverSessions
        };
        if (nextGeneral != currentGeneral)
        {
            await general.SaveAsync(nextGeneral, cancellationToken);
        }

        return await mapping.ToContractAsync(nextGeneral, cancellationToken);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
