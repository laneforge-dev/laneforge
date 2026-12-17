using Laneforge.App.Costs.Budgets.GetBudgets;
using Laneforge.App.Costs.Budgets.UpdateBudgets;
using Laneforge.App.Costs.Insights.Apply;
using Laneforge.App.Costs.Report;
using Laneforge.App.Costs.UsageLimits.Get;
using Laneforge.App.Costs.UsageLimits.Refresh;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Costs.Requests;
using Laneforge.Contracts.Costs.Responses;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Costs;

internal static class CostEndpoints
{
    public static IEndpointRouteBuilder MapCostEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Costs.Summary, static async (
                    [FromQuery] DateTimeOffset? from,
                    [FromQuery] DateTimeOffset? to,
                    [FromQuery] int? tzOffset,
                    [FromQuery] Guid? repositoryId,
                    [FromQuery] string? agent,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                await mediator.Send(new GetCostReportQuery(from, to, tzOffset ?? 0, repositoryId, string.IsNullOrEmpty(agent) ? null : agent), cancellationToken))
            .WithName("GetCosts").WithTags("Costs").Produces<CostSummaryContract>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapGet(ApiRoutes.Costs.Budgets, static async ([FromQuery] int? tzOffset, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetBudgetsQuery(tzOffset ?? 0), cancellationToken))
            .WithName("GetBudgets").WithTags("Costs").Produces<IReadOnlyList<BudgetStatusContract>>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapPut(ApiRoutes.Costs.Budgets, static async ([FromBody] UpdateBudgetsRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(
                    new UpdateBudgetsCommand(
                        request.DailyUsd,
                        request.DailyAtLimit,
                        request.WeeklyUsd,
                        request.WeeklyAtLimit,
                        request.MonthlyUsd,
                        request.MonthlyAtLimit,
                        request.PerAgentUsd,
                        request.PerAgentAtLimit,
                        request.WarnAtPercent),
                    cancellationToken))
            .WithName("UpdateBudgets").WithTags("Costs").Produces<BudgetSettingsContract>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapPost(ApiRoutes.Costs.ApplyInsight, static async ([FromRoute] string kind, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new ApplyCostInsightCommand(kind), cancellationToken))
            .WithName("ApplyCostInsight").WithTags("Costs").Produces<SettingsContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        endpoints.MapGet(ApiRoutes.UsageLimits.Collection, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetUsageLimitsQuery(), cancellationToken))
            .WithName("GetUsageLimits").WithTags("UsageLimits").Produces<GetUsageLimitsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapPost(ApiRoutes.UsageLimits.Refresh, static async ([FromQuery] string? agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RefreshUsageLimitsCommand(string.IsNullOrEmpty(agentId) ? null : agentId), cancellationToken))
            .WithName("RefreshUsageLimits").WithTags("UsageLimits").Produces<GetUsageLimitsResponse>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        return endpoints;
    }
}
