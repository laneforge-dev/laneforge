using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;
using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class LaneHistoryEndpointTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetLaneHistory_Should_ListCommitsNewestFirstThenUncommittedAndLaneStashes_When_LaneHasAll()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int First; }\n", lanePath);
        repository.CommitAll("First change", lanePath);
        repository.WriteFile("src/Other.cs", "class Other;\n", lanePath);
        repository.CommitAll("Second change", lanePath);
        repository.WriteFile("notes.txt", "stashed\n", lanePath);
        repository.Git(lanePath, "add", "notes.txt");
        repository.Git(lanePath, "stash", "push", "-m", "parked notes");
        repository.WriteFile("src/App.cs", "class App { int Draft; }\n", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var history = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneHistory, registered.Id, "branch:lf/lane"),
            LaneforgeJsonContext.Default.GetLaneHistoryResponse,
            Token);

        history!.Commits.Select(commit => commit.Subject).Should().Equal("Second change", "First change");
        history.Commits[0].Files.Should().Equal(new HistoryFileContract("src/Other.cs", FileChangeKindContract.Added));
        history.Uncommitted.Select(file => file.Path).Should().Equal("src/App.cs");
        history.Stashes.Should().ContainSingle(stash => stash.Message == "parked notes")
            .Which.Files.Select(file => file.Path).Should().Equal("notes.txt");
    }

    [Fact]
    public async Task GetLaneHistory_Should_Return404_When_LaneIsUnknown()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneHistory, registered.Id, "branch:nope"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
