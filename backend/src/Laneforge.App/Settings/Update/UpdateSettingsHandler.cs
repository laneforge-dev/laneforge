using Laneforge.Agents.Models.Identity;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Mediator;

namespace Laneforge.App.Settings.Update;

internal sealed class UpdateSettingsHandler(
    ISettings<GeneralSettings> general,
    ISettings<AgentsSettings> agents,
    SettingsViews views) : ICommandHandler<UpdateSettingsCommand, SettingsContract>
{
    public async ValueTask<SettingsContract> Handle(UpdateSettingsCommand command, CancellationToken cancellationToken)
    {
        var currentAgents = agents.Current;
        var nextAgents = currentAgents;
        foreach (var path in command.Agents ?? [])
        {
            nextAgents = nextAgents.WithExecutablePath(new AgentId(path.AgentId), Normalize(path.ExecutablePath));
        }

        foreach (var choice in command.AgentModels ?? [])
        {
            nextAgents = nextAgents.WithModelDefault(new AgentId(choice.AgentId), Normalize(choice.Model), Normalize(choice.Effort));
        }

        if (!ReferenceEquals(nextAgents, currentAgents))
        {
            await agents.SaveAsync(nextAgents, cancellationToken);
        }

        var currentGeneral = general.Current;
        var nextGeneral = currentGeneral with
        {
            DefaultMode = command.DefaultMode ?? currentGeneral.DefaultMode,
            Editor = command.Editor is null ? currentGeneral.Editor : Normalize(command.Editor),
            DiscoverSessions = command.DiscoverSessions ?? currentGeneral.DiscoverSessions
        };
        if (nextGeneral != currentGeneral)
        {
            await general.SaveAsync(nextGeneral, cancellationToken);
        }

        return views.ToContract(nextGeneral);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
