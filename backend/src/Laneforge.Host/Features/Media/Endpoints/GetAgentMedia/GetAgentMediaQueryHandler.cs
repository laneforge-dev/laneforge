using Laneforge.Contracts.Features.Media.Endpoints.GetAgentMedia;
using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Media.Extensions;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Media.Endpoints.GetAgentMedia;

internal sealed class GetAgentMediaQueryHandler(ILaneforgeDatabase database, ISessionMediaRegistry registry)
    : IQueryHandler<GetAgentMediaQuery, GetAgentMediaResponse>
{
    public async ValueTask<GetAgentMediaResponse> Handle(GetAgentMediaQuery query, CancellationToken cancellationToken)
    {
        await database.AgentSessions.GetRequiredAsync(query.AgentId, cancellationToken);
        MediaQueryValues.TryParseKind(query.Kind, out var kind);
        MediaQueryValues.TryParseSources(query.Sources, out var sources);

        var page = await registry.ListAsync(
            query.AgentId,
            new MediaQuery(
                kind switch
                {
                    AgentMediaKindContract.Image => MediaKind.Image,
                    AgentMediaKindContract.File => MediaKind.File,
                    _ => null
                },
                sources.ToSources(),
                query.Search,
                query.Before,
                query.Around,
                query.Limit),
            cancellationToken);

        return new GetAgentMediaResponse(
            [.. page.Items.Select(media => media.ToContract(MediaFiles.IsMissing(media)))],
            page.NextCursor,
            page.Total);
    }
}
