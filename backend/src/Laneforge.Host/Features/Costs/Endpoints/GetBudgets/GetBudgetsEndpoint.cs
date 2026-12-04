using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.GetBudgets;

internal sealed class GetBudgetsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Costs.Budgets,
                async ([FromQuery] int? tzOffset, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetBudgetsQuery(tzOffset ?? 0), cancellationToken)))
            .WithName("GetBudgets")
            .WithTags("Costs")
            .Produces<BudgetStatusContract[]>()
            .ProducesStandardErrors();
    }
}
