using Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;
using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.SessionImports.Extensions;

namespace Laneforge.Host.Features.SessionImports.Endpoints.ImportSessions;

internal sealed class ImportSessionsCommandHandler(
    ObservedSessionIngestor ingestor,
    ILaneforgeDatabase database,
    AgentSessionManager manager,
    LiveSessionRegistry liveSessions) : ICommandHandler<ImportSessionsCommand, ImportSessionsResponse>
{
    public async ValueTask<ImportSessionsResponse> Handle(ImportSessionsCommand command, CancellationToken cancellationToken)
    {
        List<AgentSessionContract> imported = [];
        List<SessionImportSkipContract> skipped = [];
        foreach (var key in command.Sessions.DistinctBy(key => (key.Vendor, key.ExternalSessionId)))
        {
            var outcome = await ingestor.ImportAsync(key.Vendor.ToVendor(), key.ExternalSessionId, cancellationToken);
            if (outcome.SessionId is { } sessionId
                && await database.AgentSessions.FindAsync(sessionId, cancellationToken) is { } session)
            {
                imported.Add(session.ToContract(manager.IsLive(session.Id), liveSessions));
            }
            else
            {
                skipped.Add(new SessionImportSkipContract(
                    key.Vendor,
                    key.ExternalSessionId,
                    (outcome.Skipped ?? Agents.Models.SessionImportSkipReason.NotFound).ToContract()));
            }
        }

        return new ImportSessionsResponse(imported, skipped);
    }
}
