using Laneforge.App.AgentCatalog.Check;
using Laneforge.App.AgentCatalog.Get;
using Laneforge.App.AgentCatalog.InstallHooks;
using Laneforge.App.AgentCatalog.ListModels;
using Laneforge.App.AgentCatalog.RefreshModels;
using Laneforge.App.AgentCatalog.RemoveHooks;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.AgentCatalog.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.AgentCatalog;

internal static class AgentCatalogEndpoints
{
    public static IEndpointRouteBuilder MapAgentCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.AgentCatalog.Collection, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetAgentCatalogQuery(), cancellationToken))
            .WithName("GetAgentCatalog").WithTags("AgentCatalog").Produces<GetAgentCatalogResponse>().ProducesStandardErrors()
            .RequireClient(ClientKind.Ui | ClientKind.Cli);

        endpoints.MapGet(ApiRoutes.AgentCatalog.Models, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetAgentModelsQuery(), cancellationToken))
            .WithName("GetAgentModels").WithTags("AgentCatalog").Produces<GetAgentModelsResponse>().ProducesStandardErrors()
            .RequireClient(ClientKind.Ui | ClientKind.Cli);

        endpoints.MapPost(ApiRoutes.AgentCatalog.ModelsRefresh, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RefreshAgentModelsCommand(), cancellationToken))
            .WithName("RefreshAgentModels").WithTags("AgentCatalog").Produces<GetAgentModelsResponse>().ProducesStandardErrors()
            .RequireClient(ClientKind.Ui);

        endpoints.MapPost(ApiRoutes.AgentCatalog.Check, static async ([FromRoute] string agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CheckAgentReadinessCommand(agentId), cancellationToken))
            .WithName("CheckAgentReadiness").WithTags("AgentCatalog").Produces<AgentCatalogEntryContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        endpoints.MapPost(ApiRoutes.AgentCatalog.Hooks, static async ([FromRoute] string agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new InstallAgentHooksCommand(agentId), cancellationToken))
            .WithName("InstallAgentHooks").WithTags("AgentCatalog").Produces<AgentCatalogEntryContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status502BadGateway, StatusCodes.Status503ServiceUnavailable).RequireClient(ClientKind.Ui);

        endpoints.MapDelete(ApiRoutes.AgentCatalog.Hooks, static async ([FromRoute] string agentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RemoveAgentHooksCommand(agentId), cancellationToken))
            .WithName("RemoveAgentHooks").WithTags("AgentCatalog").Produces<AgentCatalogEntryContract>()
            .ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status502BadGateway, StatusCodes.Status503ServiceUnavailable).RequireClient(ClientKind.Ui);

        return endpoints;
    }
}
