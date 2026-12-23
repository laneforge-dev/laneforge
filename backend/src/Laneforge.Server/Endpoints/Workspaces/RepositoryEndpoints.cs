using Laneforge.App.Workspaces.Repositories.Branches;
using Laneforge.App.Workspaces.Repositories.Discover;
using Laneforge.App.Workspaces.Repositories.Initialize;
using Laneforge.App.Workspaces.Repositories.List;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.List;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.MakeDefault;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Remove;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Contracts.Workspaces.Requests;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Workspaces;

internal static class RepositoryEndpoints
{
    public static IEndpointRouteBuilder MapRepositoryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Repositories.Collection, static async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetRepositoriesQuery(), cancellationToken))
            .WithName("GetRepositories").WithTags("Repositories").Produces<IReadOnlyList<RepositoryContract>>().ProducesStandardErrors().RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.Collection, static async ([FromBody] RegisterRepositoryRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var result = await mediator.Send(new RegisterRepositoryCommand(request.Path, request.BaseBranch), cancellationToken);
                    return result.Added
                        ? (IResult)TypedResults.Created(RepositoryLocation(result.Repository.Id), result.Repository)
                        : TypedResults.Ok(result.Repository);
                })
            .WithName("RegisterRepository").WithTags("Repositories").Produces<RepositoryContract>().Produces<RepositoryContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.Initialize, static async ([FromBody] InitializeRepositoryRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var repository = await mediator.Send(new InitializeRepositoryCommand(request.Path ?? string.Empty), cancellationToken);
                    return TypedResults.Created(RepositoryLocation(repository.Id), repository);
                })
            .WithName("InitializeRepository").WithTags("Repositories").Produces<RepositoryContract>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.Discover, static async ([FromQuery] string? path, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new DiscoverRepositoriesQuery(path ?? string.Empty), cancellationToken))
            .WithName("DiscoverRepositories").WithTags("Repositories").Produces<DiscoverRepositoriesResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapDelete(ApiRoutes.Repositories.ById, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new RemoveRepositoryCommand(repositoryId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("RemoveRepository").WithTags("Repositories").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.Branches, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetRepositoryBranchesQuery(repositoryId), cancellationToken))
            .WithName("GetRepositoryBranches").WithTags("Repositories").Produces<GetRepositoryBranchesResponse>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapGet(ApiRoutes.Repositories.TaskPrefixes, static async ([FromRoute] Guid repositoryId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new GetTaskPrefixesQuery(repositoryId), cancellationToken))
            .WithName("GetTaskPrefixes").WithTags("Repositories").Produces<IReadOnlyList<RepositoryTaskPrefixContract>>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapPost(ApiRoutes.Repositories.TaskPrefixes, static async ([FromRoute] Guid repositoryId, [FromBody] TaskPrefixRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new AddTaskPrefixCommand(repositoryId, request.Prefix), cancellationToken))
            .WithName("AddTaskPrefix").WithTags("Repositories").Produces<RepositoryContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        app.MapPut(ApiRoutes.Repositories.TaskPrefixDefault, static async ([FromRoute] Guid repositoryId, [FromBody] TaskPrefixRequest request, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new MakeDefaultTaskPrefixCommand(repositoryId, request.Prefix), cancellationToken))
            .WithName("MakeDefaultTaskPrefix").WithTags("Repositories").Produces<RepositoryContract>().ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        app.MapDelete(ApiRoutes.Repositories.TaskPrefixById, static async ([FromRoute] Guid repositoryId, [FromRoute] string prefix, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new RemoveTaskPrefixCommand(repositoryId, prefix), cancellationToken))
            .WithName("RemoveTaskPrefix").WithTags("Repositories").Produces<RepositoryContract>().ProducesStandardErrors(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict).RequireClient(ClientKind.Ui);

        return app;
    }

    private static string RepositoryLocation(Guid repositoryId) =>
        ApiRoutes.Repositories.ById.Replace("{repositoryId}", repositoryId.ToString(), StringComparison.Ordinal);
}
