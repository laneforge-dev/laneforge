using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.GetCosts;

internal sealed class GetCostsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Costs.Summary,
                async (
                    [FromQuery] DateTimeOffset? from,
                    [FromQuery] DateTimeOffset? to,
                    [FromQuery] int? tzOffset,
                    [FromQuery] Guid? repositoryId,
                    [FromQuery] string? vendor,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new GetCostsQuery(from, to, tzOffset ?? 0, repositoryId, ParseVendor(vendor)),
                        cancellationToken)))
            .WithName("GetCosts")
            .WithTags("Costs")
            .Produces<CostSummaryContract>()
            .ProducesStandardErrors();
    }

    private static AgentVendorContract? ParseVendor(string? vendor) =>
        string.IsNullOrEmpty(vendor)
            ? null
            : Enum.TryParse<AgentVendorContract>(vendor, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
                ? parsed
                : (AgentVendorContract)(-1);
}
