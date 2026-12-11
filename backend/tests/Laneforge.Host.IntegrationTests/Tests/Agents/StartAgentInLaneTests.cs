using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Store.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class StartAgentInLaneTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<LaneContract> CreateLaneAsync(HttpClient client, Guid repositoryId, string name)
    {
        using var response = await client.PostAsJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Lanes, repositoryId),
            new CreateLaneRequest(name),
            LaneforgeJsonContext.Default.CreateLaneRequest,
            Token);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.LaneContract, Token))!;
    }

    public static TheoryData<AgentVendorContract> Vendors => new(AgentVendorContract.ClaudeCode, AgentVendorContract.Codex);

    private static StartAgentRequest InLane(AgentVendorContract vendor, Guid repositoryId, string laneName, string prompt) =>
        new(vendor, repositoryId, laneName, prompt, ExistingLane: true);

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task StartAgent_Should_ReuseLaneWorktree_When_ExistingLaneIsSet(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await CreateLaneAsync(server.Client, registered.Id, "reused");
        var worktreesBefore = repository.Git(repository.Path, "worktree", "list");

        using var response = await AgentApi.PostStartAsync(server.Client, InLane(vendor, registered.Id, "reused", "hello"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var session = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        session.Vendor.Should().Be(vendor);
        session.Cwd.Should().Be(lane.WorktreePath);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);
        repository.Git(repository.Path, "worktree", "list").Should().Be(worktreesBefore);
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task StartAgent_Should_KeepLane_When_StartInExistingLaneFails(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(
            cancellationToken: Token,
            configureServices: services =>
            {
                services.RemoveAll<IAgentVendor>();
                services.AddSingleton<IAgentVendor>(new ThrowingAgentVendor(AgentVendor.Codex, new IOException("disk gone")));
                services.AddSingleton<IAgentVendor>(new ThrowingAgentVendor(AgentVendor.ClaudeCode, new IOException("disk gone")));
            });
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var lane = await CreateLaneAsync(server.Client, registered.Id, "kept");

        using var response = await AgentApi.PostStartAsync(server.Client, InLane(vendor, registered.Id, "kept", "hello"), Token);

        response.IsSuccessStatusCode.Should().BeFalse();
        Directory.Exists(lane.WorktreePath).Should().BeTrue();
        repository.Git(repository.Path, "branch", "--list", "lf/kept").Trim().Should().NotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task StartAgent_Should_Return409LaneBusy_When_AgentIsStillLiveInLane(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var first = await AgentApi.StartAsync(server.Client, registered.Id, "busy", "hello", Token, vendor);
        await AgentApi.WaitForEventsAsync(server.Client, first.Id, list => AgentApi.IdleCount(list) == 1, Token);

        using var response = await AgentApi.PostStartAsync(server.Client, InLane(vendor, registered.Id, "busy", "again"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneBusy);
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task StartAgent_Should_StartSecondRunInSameWorktree_When_FirstRunStopped(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var first = await AgentApi.StartAsync(server.Client, registered.Id, "second-run", "hello", Token, vendor);
        await AgentApi.WaitForEventsAsync(server.Client, first.Id, list => AgentApi.IdleCount(list) == 1, Token);
        await AgentApi.StopAsync(server.Client, first.Id, Token);

        using var response = await AgentApi.PostStartAsync(server.Client, InLane(vendor, registered.Id, "second-run", "again"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var second = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        second.Id.Should().NotBe(first.Id);
        second.Vendor.Should().Be(vendor);
        second.Cwd.Should().Be(first.Cwd);
        second.LaneId.Should().Be(first.LaneId);
    }

    [Theory]
    [MemberData(nameof(Vendors))]
    public async Task StartAgent_Should_Return404AndCreateNothing_When_ExistingLaneIsUnknown(AgentVendorContract vendor)
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(server.Client, InLane(vendor, registered.Id, "missing", "hello"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneNotFound);
        repository.Git(repository.Path, "branch", "--list", "lf/*").Trim().Should().BeEmpty();
    }
}
