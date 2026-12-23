using Laneforge.App.Abstraction.Events;
using Laneforge.App.AgentCatalog;
using Laneforge.App.Jobs;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Microsoft.Extensions.Hosting;

namespace Laneforge.App.Settings;

internal sealed class SettingsChangeReactions(
    ISettings<GeneralSettings> general,
    ISettings<AgentsSettings> agents,
    ISettings<LastUsedAgentSettings> lastUsed,
    IClientEventPublisher events,
    JobTrigger<AgentReadinessRefresher> readiness) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        general.Changed += OnGeneralChanged;
        agents.Changed += OnAgentsChanged;
        lastUsed.Changed += OnLastUsedChanged;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        general.Changed -= OnGeneralChanged;
        agents.Changed -= OnAgentsChanged;
        lastUsed.Changed -= OnLastUsedChanged;
        return Task.CompletedTask;
    }

    private void OnGeneralChanged(GeneralSettings settings) =>
        events.Publish(new SettingsChangedEvent(SettingsGroups.General));

    private void OnLastUsedChanged(LastUsedAgentSettings settings) =>
        events.Publish(new SettingsChangedEvent(SettingsGroups.LastUsed));

    private void OnAgentsChanged(AgentsSettings settings)
    {
        events.Publish(new SettingsChangedEvent(SettingsGroups.Agents));
        readiness.Request();
    }
}
