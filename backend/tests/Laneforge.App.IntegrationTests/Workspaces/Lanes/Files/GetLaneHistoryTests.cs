using System.Globalization;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneHistory;
using Laneforge.Git.Models.History;
using Laneforge.Testing.Git;

namespace Laneforge.App.IntegrationTests.Workspaces.Lanes.Files;

public sealed class GetLaneHistoryTests
{
    [Theory]
    [InlineData(3, 3, false)]
    [InlineData(50, 50, false)]
    [InlineData(51, 50, true)]
    [InlineData(121, 50, true)]
    public async Task History_lists_at_most_fifty_commits_and_says_when_more_exist(int existing, int listed, bool hasMore)
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.Git.State.Branches[world.RepositoryPath]["lf/feature"] = FakeGitState.NewSha();
        world.Git.State.Commits[world.RepositoryPath] =
        [
            .. Enumerable.Range(1, existing).Select(number =>
                new GitCommit(FakeGitState.NewSha(), "Commit " + number.ToString(CultureInfo.InvariantCulture), "Ada", DateTimeOffset.UnixEpoch, []))
        ];

        var history = await world.Harness.QueryAsync(new GetLaneHistoryQuery(repository.Id, lane.Id));

        history.Commits.Should().HaveCount(listed);
        history.Commits[0].Subject.Should().Be("Commit 1");
        history.HasMoreCommits.Should().Be(hasMore);
    }
}
