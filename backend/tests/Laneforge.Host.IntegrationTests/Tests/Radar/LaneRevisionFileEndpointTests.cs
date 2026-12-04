using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;
using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Host.IntegrationTests.Tests.Radar;

public sealed class LaneRevisionFileEndpointTests
{
    private const string LaneId = "branch:lf/lane";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetLaneCommitFile_Should_ReturnParentAndCommitContent_When_CommitModifiesFile()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int First; }\n", lanePath);
        repository.CommitAll("First change", lanePath);
        var parent = Head(repository, lanePath);
        repository.WriteFile("src/App.cs", "class App { int Second; }\n", lanePath);
        repository.CommitAll("Second change", lanePath);
        var sha = Head(repository, lanePath);
        repository.WriteFile("src/App.cs", "class App { int Draft; }\n", lanePath);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var file = await GetAsync(server, ApiRoutes.Repositories.LaneCommitFile, registered.Id, sha, "src/App.cs");

        file.Original.Should().Be("class App { int First; }\n");
        file.Modified.Should().Be("class App { int Second; }\n");
        file.Commit.Should().Be(sha);
        file.ParentCommit.Should().Be(parent);
        file.LaneId.Should().Be(LaneId);
    }

    [Fact]
    public async Task GetLaneCommitFile_Should_ReturnNullOriginal_When_CommitIsTheRootCommit()
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        var root = repository.Git(null, "rev-list", "--max-parents=0", "HEAD").Trim();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var file = await GetAsync(server, ApiRoutes.Repositories.LaneCommitFile, registered.Id, root, "src/App.cs");

        file.Original.Should().BeNull();
        file.ParentCommit.Should().BeNull();
        file.Modified.Should().Be("class App {}\n");
    }

    [Fact]
    public async Task GetLaneStashFile_Should_ReturnBaseAndStashedContent_When_StashHasTrackedAndUntrackedFiles()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        repository.WriteFile("src/App.cs", "class App { int Parked; }\n", lanePath);
        repository.WriteFile("notes/todo.txt", "untracked\n", lanePath);
        repository.Git(lanePath, "stash", "push", "--include-untracked", "-m", "parked work");
        var sha = repository.Git(lanePath, "rev-parse", "stash@{0}").Trim();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        var tracked = await GetAsync(server, ApiRoutes.Repositories.LaneStashFile, registered.Id, sha, "src/App.cs");
        var untracked = await GetAsync(server, ApiRoutes.Repositories.LaneStashFile, registered.Id, sha, "notes/todo.txt");
        var history = await server.Client.GetFromJsonAsync(
            HostApi.Route(ApiRoutes.Repositories.LaneHistory, registered.Id, LaneId),
            LaneforgeJsonContext.Default.GetLaneHistoryResponse,
            Token);

        tracked.Original.Should().Be("class App {}\n");
        tracked.Modified.Should().Be("class App { int Parked; }\n");
        untracked.Original.Should().BeNull();
        untracked.Modified.Should().Be("untracked\n");
        var stash = history!.Stashes.Should().ContainSingle().Subject;
        stash.Sha.Should().Be(sha);
        stash.Files.Should().BeEquivalentTo(
            [
                new HistoryFileContract("notes/todo.txt", FileChangeKindContract.Added),
                new HistoryFileContract("src/App.cs", FileChangeKindContract.Modified)
            ]);
    }

    [Fact]
    public async Task GetLaneStashFile_Should_Return404_When_ShaIsAPlainCommit()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            Url(ApiRoutes.Repositories.LaneStashFile, registered.Id, Head(repository, lanePath), "src/App.cs"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneRevisionNotFound);
    }

    [Fact]
    public async Task GetLaneCommitFile_Should_Return404_When_CommitIsUnknown()
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            Url(ApiRoutes.Repositories.LaneCommitFile, registered.Id, new string('a', 40), "src/App.cs"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneRevisionNotFound);
    }

    [Fact]
    public async Task GetLaneCommitFile_Should_Return404_When_FileIsNotInCommit()
    {
        using var repository = GitTestRepository.Create();
        var lanePath = repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(
            Url(ApiRoutes.Repositories.LaneCommitFile, registered.Id, Head(repository, lanePath), "missing.txt"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.LaneFileNotFound);
    }

    [Theory]
    [InlineData("abc1234", "src/App.cs", "Sha")]
    [InlineData("HEAD", "src/App.cs", "Sha")]
    [InlineData("0123456789abcdef0123456789abcdef01234567", "../secret.txt", "Path")]
    public async Task GetLaneCommitFile_Should_Return400_When_ShaOrPathIsInvalid(string sha, string path, string field)
    {
        using var repository = GitTestRepository.Create();
        repository.AddWorktree("lane", "lf/lane");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);

        using var response = await server.Client.GetAsync(Url(ApiRoutes.Repositories.LaneCommitFile, registered.Id, sha, path), Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorFields.Should().Equal(field);
    }

    private static string Head(GitTestRepository repository, string worktreePath) =>
        repository.Git(worktreePath, "rev-parse", "HEAD").Trim();

    private static string Url(string template, Guid repositoryId, string sha, string path) =>
        $"{HostApi.Route(template, repositoryId, LaneId).Replace("{sha}", sha)}?path={Uri.EscapeDataString(path)}";

    private static async Task<LaneRevisionFileContract> GetAsync(
        HostTestServer server,
        string template,
        Guid repositoryId,
        string sha,
        string path) =>
        (await server.Client.GetFromJsonAsync(
            Url(template, repositoryId, sha, path),
            LaneforgeJsonContext.Default.LaneRevisionFileContract,
            Token))!;
}
