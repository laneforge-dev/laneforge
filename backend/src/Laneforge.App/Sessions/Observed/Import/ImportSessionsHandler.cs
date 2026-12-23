using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Responses;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Import;

internal sealed class ImportSessionsHandler(
    IAgentFactory agents,
    ILaneforgeStore store,
    ObservedIngestion ingestion,
    ISettings<AgentsSettings> agentSettings,
    SessionViews views) : ICommandHandler<ImportSessionsCommand, ImportSessionsResponse>
{
    public async ValueTask<ImportSessionsResponse> Handle(ImportSessionsCommand command, CancellationToken cancellationToken)
    {
        var imported = new List<AgentSessionContract>();
        var skipped = new List<SessionImportSkipContract>();
        var seen = new HashSet<SessionImportKey>();
        foreach (var key in command.Sessions)
        {
            var agentId = new AgentId(key.AgentId);
            if (!seen.Add(new SessionImportKey(agentId, key.ExternalSessionId)))
            {
                continue;
            }

            var outcome = await ImportOneAsync(agentId, key.ExternalSessionId, cancellationToken);
            if (outcome.SessionId is { } sessionId && await store.AgentSessions.FindActiveAsync(sessionId, cancellationToken) is { } session)
            {
                imported.Add(await views.ToContractAsync(session, cancellationToken));
            }
            else
            {
                skipped.Add(new SessionImportSkipContract(key.AgentId, key.ExternalSessionId, Mapper.Map(outcome.Skipped ?? SessionImportSkipReason.NotFound)));
            }
        }

        return new ImportSessionsResponse(imported, skipped);
    }

    private async Task<SessionImportOutcome> ImportOneAsync(AgentId agentId, string externalSessionId, CancellationToken cancellationToken)
    {
        IAgent agent;
        try
        {
            agent = agents.Get(agentId);
        }
        catch (AgentNotFoundException)
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.NotFound);
        }

        var existing = await store.AgentSessions.FindByExternalIdAsync(agentId, externalSessionId, cancellationToken);
        if (existing is not null && await store.IsBlockedAsync(existing, cancellationToken))
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.Deleted);
        }

        if (existing is { DeletedAt: null })
        {
            return SessionImportOutcome.Imported(existing.Id);
        }

        var settings = agentSettings.Current.For(agentId);
        if (await agent.ObservedSessions.FindAsync(externalSessionId, settings, cancellationToken) is not { } source)
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.NotFound);
        }

        var details = await agent.ObservedSessions.ReadDetailsAsync(source, settings, cancellationToken);
        return await ingestion.ImportAsync(agentId, details.Head, cancellationToken);
    }
}
