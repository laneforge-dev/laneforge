using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Files;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class WorkspaceWorld : IAsyncDisposable
{
    private readonly TestStore _store;
    private readonly Action<AppHarnessBuilder>? _configure;
    private readonly string _root;

    private WorkspaceWorld(TestStore store, Action<AppHarnessBuilder>? configure, string root, FakeGit git, FakeGitHub gitHub, FakeConflictRadar radar)
    {
        _store = store;
        _configure = configure;
        _root = root;
        Git = git;
        GitHub = gitHub;
        Radar = radar;
        RepositoryPath = Path.Combine(root, "repo");
    }

    public AppHarness Harness { get; private set; } = null!;

    public FakeGit Git { get; }

    public FakeGitHub GitHub { get; }

    public FakeConflictRadar Radar { get; }

    public string RepositoryPath { get; }

    public string Root => _root;

    public static async Task<WorkspaceWorld> CreateAsync(Action<AppHarnessBuilder>? configure = null)
    {
        var root = Path.Combine(Path.GetTempPath(), "laneforge-w-" + Guid.NewGuid().ToString("N"));
        var repositoryPath = Path.Combine(root, "repo");
        Directory.CreateDirectory(repositoryPath);
        var store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);
        var world = new WorkspaceWorld(store, configure, root, new FakeGit().WithRepository(repositoryPath), new FakeGitHub(), new FakeConflictRadar());
        world.Harness = await world.StartAsync();
        return world;
    }

    public async Task RestartAsync()
    {
        await Harness.DisposeAsync();
        Harness = await StartAsync();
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
        await _store.DisposeAsync();
        TestDirectory.Delete(_root);
    }

    private async Task<AppHarness> StartAsync()
    {
        var builder = AppHarness.Create()
            .WithStore(_store)
            .WithGit(Git)
            .WithGitHub(GitHub)
            .WithConflictRadar(Radar)
            .WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false");
        _configure?.Invoke(builder);
        var harness = builder.Build();
        await harness.InitializeAsync();
        return harness;
    }
}
