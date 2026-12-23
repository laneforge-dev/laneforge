using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Repositories.List;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Events;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RepositoryTests
{
    [Fact]
    public async Task Register_adds_the_repository_with_its_main_lane()
    {
        await using var world = await WorkspaceWorld.CreateAsync();

        var result = await world.Harness.SendAsync(new RegisterRepositoryCommand(world.RepositoryPath, null));

        result.Added.Should().BeTrue();
        result.Repository.BaseBranch.Should().Be("main");
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.Where(lane => lane.RepositoryId == result.Repository.Id).ToListAsync(token));
        lanes.Should().ContainSingle().Which.Kind.Should().Be(LaneKind.Main);
        lanes[0].Id.Should().Be(result.Repository.MainLaneId);
        world.Harness.ClientEvents.Should().HavePublished<RepositoryAdded>(added => added.Repository.Id == result.Repository.Id && added.Repository.MainLaneId == result.Repository.MainLaneId && added.Repository.TaskPrefixes.Count == 0);
    }

    [Fact]
    public async Task Registering_the_same_repository_twice_returns_the_existing_one()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var first = await world.RegisterAsync();

        var second = await world.Harness.SendAsync(new RegisterRepositoryCommand(world.RepositoryPath, null));

        second.Added.Should().BeFalse();
        second.Repository.Id.Should().Be(first.Id);
        (await world.Harness.QueryAsync(new GetRepositoriesQuery())).Should().ContainSingle();
        world.Harness.ClientEvents.Published<RepositoryAdded>().Should().ContainSingle();
    }

    [Fact]
    public async Task Remove_deletes_the_repository_and_publishes_the_removal()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        await world.Harness.SendAsync(new RemoveRepositoryCommand(repository.Id));

        (await world.Harness.QueryAsync(new GetRepositoriesQuery())).Should().BeEmpty();
        world.Harness.ClientEvents.Should().HavePublished<RepositoryRemoved>(removed => removed.RepositoryId == repository.Id);
    }
}
