using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.Sessions.Start;

[ScopedService]
internal sealed class StartAgentChooser(IAgentFactory agents, IAgentAvailability availability, ISettings<GeneralSettings> general)
{
    public async Task<IAgent> ChooseAsync(string? requested, CancellationToken cancellationToken)
    {
        if (requested is not null)
        {
            var agent = agents.Get(new AgentId(requested));
            await availability.EnsureReadyAsync(agent.Descriptor.Id, cancellationToken);
            return agent;
        }

        var preferred = general.Current.PreferredAgent;
        foreach (var candidate in agents.All)
        {
            if (candidate.Descriptor.Id.Value == preferred)
            {
                await availability.EnsureReadyAsync(candidate.Descriptor.Id, cancellationToken);
                return candidate;
            }
        }

        AgentUnavailableException? first = null;
        foreach (var candidate in agents.All)
        {
            try
            {
                await availability.EnsureReadyAsync(candidate.Descriptor.Id, cancellationToken);
                return candidate;
            }
            catch (AgentUnavailableException exception)
            {
                first ??= exception;
            }
        }

        throw first ?? (Exception)new AgentNotFoundException(new AgentId(preferred ?? string.Empty));
    }
}
