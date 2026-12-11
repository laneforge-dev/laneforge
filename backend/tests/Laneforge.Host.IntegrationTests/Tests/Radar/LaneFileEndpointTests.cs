namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class LaneFileEndpointTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetLaneFile_Should_ReturnMergeBaseAndWorktreeContent_When_FileIsModified()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int Lane; }\n", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var file = await GetAsync(server, registered.Id, "branch:lf/lane", "src/App.cs");

        file.Original.Should().Be("class App {}\n");
        file.Modified.Should().Be("class App { int Lane; }\n");
        file.MergeBaseCommit.Should().HaveLength(40);
        file.IsBinary.Should().BeFalse();
    }

    [Fact]
    public async Task GetLaneFile_Should_CompareWithLaneHead_When_OnlyUncommittedChangesAreRequested()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int Committed; }\n", lanePath);
        repository.CommitAll("Committed change", lanePath);
        repository.WriteFile("src/App.cs", "class App { int Committed; int Pending; }\n", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var sinceBase = await GetAsync(server, registered.Id, "lf/lane", "src/App.cs");
        var uncommitted = (await server.Client.GetFromJsonAsync(
            $"{Url(registered.Id, "lf/lane", "src/App.cs")}&uncommittedOnly=true",
            LaneforgeJsonContext.Default.GetLaneFileResponse,
            Token))!;

        sinceBase.Original.Should().Be("class App {}\n");
        uncommitted.Original.Should().Be("class App { int Committed; }\n");
        uncommitted.Modified.Should().Be("class App { int Committed; int Pending; }\n");
        uncommitted.MergeBaseCommit.Should().NotBe(sinceBase.MergeBaseCommit);
    }

    [Fact]
    public async Task GetLaneFile_Should_ReturnNullOriginal_When_FileIsNewOnBranchLane()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("lf/plain");
        repository.Checkout("lf/plain");
        repository.WriteFile("docs/new.md", "new\n");
        repository.CommitAll("New doc");
        repository.Checkout("main");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var file = await GetAsync(server, registered.Id, "lf/plain", "docs/new.md");

        file.Original.Should().BeNull();
        file.Modified.Should().Be("new\n");
    }

    [Fact]
    public async Task GetLaneFile_Should_FlagBinary_When_FileContainsNullBytes()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await File.WriteAllBytesAsync(Path.Combine(lanePath, "image.bin"), [1, 0, 2, 0], Token);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var file = await GetAsync(server, registered.Id, "lf/lane", "image.bin");

        file.IsBinary.Should().BeTrue();
        file.Modified.Should().BeNull();
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("src/../../x")]
    [InlineData("")]
    public async Task GetLaneFile_Should_Return400_When_PathLeavesTheRepository(string path)
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(Url(registered.Id, "lf/lane", path), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal("Path");
    }

    [Fact]
    public async Task GetLaneFile_Should_Return404_When_FileExistsNowhere()
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(Url(registered.Id, "lf/lane", "missing.txt"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneFileNotFound);
    }

    [Fact]
    public async Task GetLaneFile_Should_Return404_When_PathTraversesSymbolicLink()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("secret.txt", "secret\n");
        Directory.CreateSymbolicLink(Path.Combine(lanePath, "linked"), repository.Path);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(Url(registered.Id, "lf/lane", "linked/secret.txt"), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneFileNotFound);
    }

    [Fact]
    public async Task GetLaneFile_Should_ReturnNewContent_When_WatcherSeesWorktreeChangeWithSameStamp()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int A; }\n", lanePath);
        var fullPath = Path.Combine(lanePath, "src", "App.cs");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        (await GetAsync(server, registered.Id, "lf/lane", "src/App.cs")).Modified.Should().Be("class App { int A; }\n");
        var stamp = File.GetLastWriteTimeUtc(fullPath);

        await File.WriteAllTextAsync(fullPath, "class App { int B; }\n", Token);
        File.SetLastWriteTimeUtc(fullPath, stamp);

        var file = await WaitForAsync(server, registered.Id, "lf/lane", "src/App.cs", next => next.Modified == "class App { int B; }\n");
        file.Modified.Should().Be("class App { int B; }\n");
    }

    [Fact]
    public async Task GetLaneFile_Should_ReturnNewContent_When_WorktreeFileChangesWithoutWatcher()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int A; }\n", lanePath);
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["RadarOptions:WatchFileSystem"] = "false" },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await GetAsync(server, registered.Id, "lf/lane", "src/App.cs");

        repository.WriteFile("src/App.cs", "class App { int Longer; }\n", lanePath);

        (await GetAsync(server, registered.Id, "lf/lane", "src/App.cs")).Modified.Should().Be("class App { int Longer; }\n");
    }

    [Fact]
    public async Task GetLaneFile_Should_ReturnCommittedContent_When_BranchLaneGetsNewCommit()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("lf/plain");
        repository.Checkout("lf/plain");
        repository.WriteFile("docs/new.md", "first\n");
        repository.CommitAll("First");
        repository.Checkout("main");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        (await GetAsync(server, registered.Id, "lf/plain", "docs/new.md")).Modified.Should().Be("first\n");

        repository.Checkout("lf/plain");
        repository.WriteFile("docs/new.md", "second\n");
        repository.CommitAll("Second");
        repository.Checkout("main");

        var file = await WaitForAsync(server, registered.Id, "lf/plain", "docs/new.md", next => next.Modified == "second\n");
        file.Modified.Should().Be("second\n");
    }

    [Fact]
    public async Task GetLaneFile_Should_ReadCommittedContent_When_CachedSnapshotStillBindsBranchToMainWorktree()
    {
        using var repository = GitTestRepository.Create();
        repository.CreateBranch("lf/plain");
        repository.Checkout("lf/plain");
        repository.WriteFile("docs/new.md", "first\n");
        repository.CommitAll("First");
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["RadarOptions:WatchFileSystem"] = "false" },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        (await GetAsync(server, registered.Id, "lf/plain", "docs/new.md")).Modified.Should().Be("first\n");

        repository.Checkout("main");

        (await GetAsync(server, registered.Id, "lf/plain", "docs/new.md")).Modified.Should().Be("first\n");
    }

    private static Task<Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile.GetLaneFileResponse> WaitForAsync(
        HostTestServer server,
        Guid repositoryId,
        string laneId,
        string path,
        Func<Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile.GetLaneFileResponse, bool> condition) =>
        Eventually.UntilAsync(
            () => GetAsync(server, repositoryId, laneId, path),
            condition,
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(100),
            Token);

    private static string Url(Guid repositoryId, string laneId, string path) =>
        $"{HostApi.Route(ApiRoutes.Repositories.LaneFile, repositoryId, laneId)}?path={Uri.EscapeDataString(path)}";

    private static async Task<Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile.GetLaneFileResponse> GetAsync(
        HostTestServer server,
        Guid repositoryId,
        string laneId,
        string path) =>
        (await server.Client.GetFromJsonAsync(Url(repositoryId, laneId, path), LaneforgeJsonContext.Default.GetLaneFileResponse, Token))!;
}
