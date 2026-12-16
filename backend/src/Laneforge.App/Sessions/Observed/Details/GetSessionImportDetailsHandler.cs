using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Details;

internal sealed class GetSessionImportDetailsHandler(
    IAgentFactory agents,
    ILaneforgeStore store,
    ISettings<AgentsSettings> agentSettings) : IQueryHandler<GetSessionImportDetailsQuery, GetSessionImportDetailsResponse>
{
    public async ValueTask<GetSessionImportDetailsResponse> Handle(GetSessionImportDetailsQuery query, CancellationToken cancellationToken)
    {
        var agentId = new AgentId(query.AgentId);
        IAgent agent;
        try
        {
            agent = agents.Get(agentId);
        }
        catch (AgentNotFoundException)
        {
            throw new SessionImportNotFoundException(query.AgentId, query.ExternalSessionId);
        }

        if (await store.AgentSessions.FindByExternalIdAsync(agentId, query.ExternalSessionId, cancellationToken) is { } existing
            && await store.IsBlockedAsync(existing, cancellationToken))
        {
            throw new SessionImportNotFoundException(query.AgentId, query.ExternalSessionId);
        }

        var settings = agentSettings.Current.For(agentId);
        var source = await agent.ObservedSessions.FindAsync(query.ExternalSessionId, settings, cancellationToken)
                     ?? throw new SessionImportNotFoundException(query.AgentId, query.ExternalSessionId);
        var details = await agent.ObservedSessions.ReadDetailsAsync(source, settings, cancellationToken);
        var head = details.Head;
        return new GetSessionImportDetailsResponse(
            query.AgentId,
            head.ExternalSessionId,
            head.Title,
            head.FirstPrompt,
            details.PromptCount,
            details.Model,
            head.Cwd,
            head.Branch,
            source.Key,
            head.LastActivityAt,
            false);
    }
}
