using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Contracts.Features.Costs.Endpoints.UpdateBudgets;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositoryBranches;
using Laneforge.Contracts.Features.Repositories.Models;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class StartAgentOptionsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetRepositoryBranches_Should_ListBaseFirstAndFlagLaneBranches_When_RepositoryHasBranches()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("develop");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "listed", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        var response = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.Branches, registered.Id),
            LaneforgeJsonContext.Default.GetRepositoryBranchesResponse,
            Token);

        response!.BaseBranch.Should().Be("main");
        response.Branches.Select(branch => (branch.Name, branch.IsBase, branch.IsLane)).Should().Equal(
            ("main", true, false),
            ("develop", false, false),
            ("lf/listed", false, true));
        response.Branches[0].HeadCommit.Should().Be(repository.Git(null, "rev-parse", "main").Trim());
    }

    [Fact]
    public async Task StartAgent_Should_ForkLaneFromRequestedBranch_When_BaseBranchIsGiven()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("develop");
        repository.Checkout("develop");
        repository.WriteFile("develop.txt", "develop\n");
        repository.CommitAll("develop work");
        var developHead = repository.Git(null, "rev-parse", "develop").Trim();
        repository.Checkout("main");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "from-develop", "hello", BaseBranch: "develop"),
            Token);
        var session = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        repository.Git(session.Cwd, "rev-parse", "HEAD").Trim().Should().Be(developHead);
        File.Exists(Path.Combine(session.Cwd, "develop.txt")).Should().BeTrue();
    }

    [Fact]
    public async Task StartAgent_Should_ReturnBadRequest_When_BaseBranchDoesNotExist()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "missing", "hello", BaseBranch: "nope"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryBaseBranchNotFound);
    }

    [Fact]
    public async Task StartAgent_Should_UseSettingsDefaults_When_RequestOmitsVendorAndOptimizations()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using (var update = await server.Client.PutAsJsonAsync(
                   ApiRoutes.Settings.Root,
                   new UpdateSettingsRequest("plan", null, null, AgentVendorContract.Codex, true, true),
                   LaneforgeJsonContext.Default.UpdateSettingsRequest,
                   Token))
        {
            update.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(null, registered.Id, "defaults", "hello"),
            Token);
        var session = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        session.Vendor.Should().Be(AgentVendorContract.Codex);
        session.Mode.Should().Be("plan");
        session.ConciseResponses.Should().BeTrue();
        session.CompactCommandOutput.Should().BeTrue();
    }

    [Fact]
    public async Task StartAgent_Should_BlockNewAgents_When_BudgetIsUsedUpAndLimitBlocks()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var first = await AgentApi.StartAsync(server.Client, registered.Id, "spender", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, first.Id, list => AgentApi.IdleCount(list) == 1, Token);
        using (var update = await server.Client.PutAsJsonAsync(
                   ApiRoutes.Costs.Budgets,
                   new UpdateBudgetsRequest(0.001, null, null, null, 75, BudgetLimitActionContract.BlockNewAgents),
                   LaneforgeJsonContext.Default.UpdateBudgetsRequest,
                   Token))
        {
            var stored = await update.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.BudgetSettingsContract, Token);
            stored!.WarnAtPercent.Should().Be(75);
            stored.AtLimit.Should().Be(BudgetLimitActionContract.BlockNewAgents);
        }

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "blocked", "hello"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.BudgetExceeded);
    }
}
