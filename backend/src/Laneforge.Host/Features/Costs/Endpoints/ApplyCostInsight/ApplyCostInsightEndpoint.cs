using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.ApplyCostInsight;

internal sealed class ApplyCostInsightEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Costs.ApplyInsight,
                async (
                    [FromRoute] string kind,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ApplyCostInsightCommand(kind), cancellationToken)))
            .WithName("ApplyCostInsight")
            .WithTags("Costs")
            .Produces<SettingsContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}
