using Laneforge.Contracts.Features.Costs.Endpoints.UpdateBudgets;
using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.UpdateBudgets;

internal sealed class UpdateBudgetsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPut(
                ApiRoutes.Costs.Budgets,
                async (
                    [FromBody] UpdateBudgetsRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(
                        new UpdateBudgetsCommand(
                            request.DailyUsd,
                            request.WeeklyUsd,
                            request.MonthlyUsd,
                            request.PerAgentUsd,
                            request.WarnAtPercent,
                            request.AtLimit),
                        cancellationToken)))
            .WithName("UpdateBudgets")
            .WithTags("Costs")
            .Produces<BudgetSettingsContract>()
            .ProducesStandardErrors();
    }
}
