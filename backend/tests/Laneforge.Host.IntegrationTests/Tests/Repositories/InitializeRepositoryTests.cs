using System.Runtime.Versioning;
using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;
using Laneforge.Contracts.Features.Repositories.Endpoints.InitializeRepository;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.IntegrationTests.Tests.Repositories;

public sealed class InitializeRepositoryTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InitializeRepository_Should_CommitEverythingOnceAndRegister()
    {
        var folder = CreateFolder("notes");
        await File.WriteAllTextAsync(Path.Combine(folder, "ideas.md"), "# Ideas\n", Token);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var git = GitTestRepository.Create();

        using var response = await PostAsync(server, folder);
        var repository = (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.RegisterRepositoryResponse, Token))!;
        var listed = (await server.Client.GetFromJsonAsync(
            ApiRoutes.Repositories.Collection,
            LaneforgeJsonContext.Default.IReadOnlyListGetRepositoriesResponse,
            Token))!;

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        git.Git(folder, "rev-list", "--count", "HEAD").Trim().Should().Be("1");
        git.Git(folder, "log", "--format=%s").Trim().Should().Be("Initial commit");
        git.Git(folder, "ls-files").Trim().Should().Be("ideas.md");
        git.Git(folder, "status", "--porcelain").Trim().Should().BeEmpty();
        repository.Name.Should().Be("notes");
        repository.BaseBranch.Should().Be(git.Git(folder, "branch", "--show-current").Trim());
        listed.Should().ContainSingle(candidate => candidate.Id == repository.Id);
    }

    [Fact]
    public async Task InitializeRepository_Should_CommitEmptyFolder()
    {
        var folder = CreateFolder("empty");
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var git = GitTestRepository.Create();

        using var response = await PostAsync(server, folder);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        git.Git(folder, "rev-list", "--count", "HEAD").Trim().Should().Be("1");
    }

    [Fact]
    public async Task InitializeRepository_Should_Return409_When_FolderIsAlreadyGit()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostAsync(server, repository.Path);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryAlreadyGit);
        repository.Git(null, "rev-list", "--count", "HEAD").Trim().Should().Be("1");
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public async Task InitializeRepository_Should_RemoveGitFolder_When_CommitFails()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unreadable files need Unix permissions.");
        var folder = CreateFolder("locked");
        var locked = Path.Combine(folder, "secret.txt");
        await File.WriteAllTextAsync(locked, "hidden", Token);
        File.SetUnixFileMode(locked, UnixFileMode.None);
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        try
        {
            using var response = await PostAsync(server, folder);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryInitializeFailed);
            Directory.Exists(Path.Combine(folder, ".git")).Should().BeFalse();
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Fact]
    public async Task InitializeRepository_Should_Return400_When_FolderIsMissing()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PostAsync(server, Path.Combine(_root, "missing"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.RepositoryPathNotFound);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string CreateFolder(string name)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static Task<HttpResponseMessage> PostAsync(HostTestServer server, string path) =>
        server.Client.PostAsJsonAsync(
            ApiRoutes.Repositories.Initialize,
            new InitializeRepositoryRequest(path),
            LaneforgeJsonContext.Default.InitializeRepositoryRequest,
            Token);
}
