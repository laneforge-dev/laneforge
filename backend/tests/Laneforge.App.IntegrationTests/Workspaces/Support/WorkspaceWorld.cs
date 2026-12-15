using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Files;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class WorkspaceWorld(AppHarness harness, FakeGit git, FakeGitHub gitHub, FakeConflictRadar radar, string root) : IAsyncDisposable
{
    public AppHarness Harness { get; } = harness;

    public FakeGit Git { get; } = git;

    public FakeGitHub GitHub { get; } = gitHub;

    public FakeConflictRadar Radar { get; } = radar;

    public string RepositoryPath { get; } = Path.Combine(root, "repo");

    public static async Task<WorkspaceWorld> CreateAsync(Action<AppHarnessBuilder>? configure = null)
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-w-" + Guid.NewGuid().ToString("N"));
        var repositoryPath = Path.Combine(root, "repo");
        Directory.CreateDirectory(repositoryPath);
        var git = new FakeGit().WithRepository(repositoryPath);
        var gitHub = new FakeGitHub();
        var radar = new FakeConflictRadar();
        var builder = AppHarness.Create()
            .WithGit(git)
            .WithGitHub(gitHub)
            .WithConflictRadar(radar)
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false");
        configure?.Invoke(builder);
        var harness = builder.Build();
        await harness.InitializeAsync();
        return new WorkspaceWorld(harness, git, gitHub, radar, root);
    }

    public async Task<RepositoryContract> RegisterAsync() =>
        (await Harness.SendAsync(new RegisterRepositoryCommand(RepositoryPath, null))).Repository;

    public async Task<LaneContract> CreateLaneAsync(Guid repositoryId, string name, bool createFolder = true)
    {
        var lane = await Harness.SendAsync(new CreateLaneCommand(repositoryId, name, null));
        if (createFolder && lane.WorktreePath is { } path)
        {
            Directory.CreateDirectory(path);
        }

        return lane;
    }

    public async ValueTask DisposeAsync()
    {
        await Harness.DisposeAsync();
        TestDirectory.Delete(root);
    }
}
