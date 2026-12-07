using Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;

namespace Laneforge.Host.Features.UsageLimits.Endpoints.RefreshUsageLimits;

internal sealed class RefreshUsageLimitsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.UsageLimits.Refresh,
                async (
                    [FromQuery] string? provider,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new RefreshUsageLimitsCommand(ParseProvider(provider)), cancellationToken)))
            .WithName("RefreshUsageLimits")
            .WithTags("UsageLimits")
            .Produces<GetUsageLimitsResponse>()
            .ProducesStandardErrors();
    }

    private static AgentVendorContract? ParseProvider(string? provider) =>
        string.IsNullOrEmpty(provider)
            ? null
            : Enum.TryParse<AgentVendorContract>(provider, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
                ? parsed
                : (AgentVendorContract)(-1);
}
