using Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.SessionImports.Exceptions;

namespace Laneforge.Host.Features.SessionImports.Endpoints.GetSessionImportDetails;

internal sealed class GetSessionImportDetailsQueryHandler(
    ObservedLogCatalog catalog,
    ILaneforgeDatabase database,
    IOptions<ObservedSessionsOptions> options,
    TimeProvider timeProvider) : IQueryHandler<GetSessionImportDetailsQuery, GetSessionImportDetailsResponse>
{
    public async ValueTask<GetSessionImportDetailsResponse> Handle(
        GetSessionImportDetailsQuery query,
        CancellationToken cancellationToken)
    {
        if (await database.DeletedSessions.ContainsAsync(query.Vendor.ToVendor(), query.ExternalSessionId, cancellationToken))
        {
            throw new SessionImportNotFoundException(query.ExternalSessionId);
        }

        var details = await catalog.DescribeAsync(
                query.Vendor.ToVendor(),
                query.ExternalSessionId,
                timeProvider.GetUtcNow() - options.Value.ImportMaxAge,
                cancellationToken)
            ?? throw new SessionImportNotFoundException(query.ExternalSessionId);
        var head = details.Head;
        return new GetSessionImportDetailsResponse(
            query.Vendor,
            head.ExternalSessionId,
            head.Title,
            details.FirstPrompt,
            details.MessageCount,
            details.Model,
            head.Cwd,
            head.Branch,
            head.Path,
            head.LastActivityAt,
            details.Truncated);
    }
}
