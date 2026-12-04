using Laneforge.Core.Lanes;
using Laneforge.Core.Lanes.Exceptions;
using Laneforge.Core.Lanes.Options;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.UnitTests.Tests.Store;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Lanes;

public sealed class LaneManagerTests : IDisposable
{
    private readonly GitTestRepository _repository = GitTestRepository.Create();
    private readonly StoreTestDatabase _database = StoreTestDatabase.Create();
    private readonly string _worktreeRoot;
    private readonly LaneManager _manager;

    public LaneManagerTests()
    {
        _worktreeRoot = Path.Combine(_repository.RootPath, "lanes");
        var git = TestPlatform.GitRunner();
        _manager = new LaneManager(
            TestPlatform.WorktreeManager(git),
            TestPlatform.GitReader(git),
            _database.Database,
            Options.Create(new LaneOptions { WorktreeRoot = _worktreeRoot }),
            TimeProvider.System);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_Should_CreateBranchWorktreeAndStoredLane_When_NameIsNew()
    {
        var repository = await AddRepositoryAsync();

        var lane = await _manager.CreateAsync(repository, "fix-login", Token);

        lane.Branch.Should().Be("lf/fix-login");
        lane.WorktreePath.Should().EndWith(Path.Combine("lanes", $"repo-{repository.Id:N}", "fix-login"));
        Directory.Exists(lane.WorktreePath).Should().BeTrue();
        _repository.Git(lane.WorktreePath, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("lf/fix-login");
        (await _database.Lanes.ForRepository(repository.Id).ToListAsync(Token)).Should().ContainSingle().Which.Should().Be(lane);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Fix")]
    [InlineData("-fix")]
    [InlineData("fix/login")]
    [InlineData("fix login")]
    public async Task CreateAsync_Should_ThrowInvalidLaneName_When_NameIsNotASlug(string name)
    {
        var repository = await AddRepositoryAsync();

        var act = () => _manager.CreateAsync(repository, name, Token);

        await act.Should().ThrowAsync<InvalidLaneNameException>();
    }

    [Fact]
    public async Task CreateAsync_Should_ThrowLaneAlreadyExists_When_LaneNameIsUsed()
    {
        var repository = await AddRepositoryAsync();
        await _manager.CreateAsync(repository, "one", Token);

        var act = () => _manager.CreateAsync(repository, "one", Token);

        await act.Should().ThrowAsync<LaneAlreadyExistsException>();
    }

    [Fact]
    public async Task CreateAsync_Should_ThrowLaneAlreadyExists_When_BranchExistsAlready()
    {
        var repository = await AddRepositoryAsync();
        _repository.CreateBranch("lf/taken");

        var act = () => _manager.CreateAsync(repository, "taken", Token);

        await act.Should().ThrowAsync<LaneAlreadyExistsException>();
    }

    [Fact]
    public async Task CreateAsync_Should_UseDifferentWorktreeFolders_When_RepositoriesHaveTheSameName()
    {
        var firstRepository = await AddRepositoryAsync();
        using var secondGitRepository = GitTestRepository.Create();
        var secondRepository = new StoredRepository(
            Guid.NewGuid(),
            secondGitRepository.Path,
            firstRepository.Name,
            "main",
            DateTimeOffset.UtcNow);
        _database.Repositories.Add(secondRepository);
        await _database.SaveChangesAsync(Token);

        var firstLane = await _manager.CreateAsync(firstRepository, "first", Token);
        var secondLane = await _manager.CreateAsync(secondRepository, "second", Token);

        Path.GetDirectoryName(firstLane.WorktreePath).Should().NotBe(Path.GetDirectoryName(secondLane.WorktreePath));
        firstLane.WorktreePath.Should().Contain($"repo-{firstRepository.Id:N}");
        secondLane.WorktreePath.Should().Contain($"repo-{secondRepository.Id:N}");
    }

    [Fact]
    public async Task RemoveAsync_Should_RemoveWorktreeBranchAndStoredLane()
    {
        var repository = await AddRepositoryAsync();
        var lane = await _manager.CreateAsync(repository, "temporary", Token);

        await _manager.RemoveAsync(repository, lane, Token);

        Directory.Exists(lane.WorktreePath).Should().BeFalse();
        _repository.Git(null, "branch", "--list", lane.Branch).Should().BeEmpty();
        (await _database.Lanes.FindAsync(lane.Id, Token)).Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_Should_CheckOutFiles_When_LanePathsExceed260Characters()
    {
        var relativePath = Path.Combine([.. Enumerable.Repeat(new string('d', 60), 4), "deep.txt"]);
        _repository.WriteFile(relativePath, "deep");
        _repository.Git(null, "-c", "core.longpaths=true", "add", "--all");
        _repository.Git(null, "-c", "core.longpaths=true", "commit", "--quiet", "--message", "Deep");
        var repository = await AddRepositoryAsync();

        var lane = await _manager.CreateAsync(repository, "deep", Token);

        var deepFile = Path.Combine(lane.WorktreePath, relativePath);
        deepFile.Length.Should().BeGreaterThan(260);
        File.ReadAllText(deepFile).Should().Be("deep");

        await _manager.RemoveAsync(repository, lane, Token);

        Directory.Exists(lane.WorktreePath).Should().BeFalse();
    }

    public void Dispose()
    {
        _database.Dispose();
        _repository.Dispose();
    }

    private async Task<StoredRepository> AddRepositoryAsync()
    {
        var repository = new StoredRepository(Guid.NewGuid(), _repository.Path, "repo", "main", DateTimeOffset.UtcNow);
        _database.Repositories.Add(repository);
        await _database.SaveChangesAsync(Token);
        return repository;
    }
}
