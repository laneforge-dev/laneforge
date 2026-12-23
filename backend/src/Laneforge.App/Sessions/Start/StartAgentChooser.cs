using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Settings;

namespace Laneforge.App.Sessions.Start;

[ScopedService]
internal sealed class StartAgentChooser(IAgentFactory agents, IAgentAvailability availability, LastUsedAgent lastUsed)
{
    public async Task<StartAgentChoice> ChooseAsync(string? requested, string? model, string? effort, CancellationToken cancellationToken)
    {
        if (requested is not null)
        {
            var agent = agents.Get(new AgentId(requested));
            await availability.EnsureReadyAsync(agent.Descriptor.Id, cancellationToken);
            return new StartAgentChoice(agent, model, effort);
        }

        var last = lastUsed.Current;
        var keepsChoice = model is null && effort is null;
        foreach (var candidate in agents.All)
        {
            if (candidate.Descriptor.Id.Value == last.AgentId && (await availability.GetAsync(candidate.Descriptor.Id, cancellationToken)).Readiness.IsUsable)
            {
                return keepsChoice ? new StartAgentChoice(candidate, last.Model, last.Effort) : new StartAgentChoice(candidate, model, effort);
            }
        }

        AgentUnavailableException? first = null;
        foreach (var candidate in agents.All)
        {
            try
            {
                await availability.EnsureReadyAsync(candidate.Descriptor.Id, cancellationToken);
                return new StartAgentChoice(candidate, model, effort);
            }
            catch (AgentUnavailableException exception)
            {
                first ??= exception;
            }
        }

        throw first ?? (Exception)new AgentNotFoundException(new AgentId(last.AgentId ?? string.Empty));
    }
}
