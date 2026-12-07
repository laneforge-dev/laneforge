using Laneforge.Core.Lanes;
using Laneforge.Core.Lanes.Exceptions;
using Laneforge.Core.Lanes.Options;
using Laneforge.Core.Store.Exceptions;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Lanes;

public sealed class LaneManagerTests : StoreTestingBase
{
    private readonly GitTestRepository _repository = GitTestRepository.Create();

    [Fact]
    public async Task CreateAsync_Should_CreateBranchWorktreeAndStoredLane_When_NameIsNew()
    {
        var repository = await AddGitRepositoryAsync();

        var lane = await CreateLaneAsync(repository, "fix-login");

        lane.Branch.Should().Be("lf/fix-login");
        lane.WorktreePath.Should().EndWith(Path.Combine("lanes", $"repo-{repository.Id:N}", "fix-login"));
        Directory.Exists(lane.WorktreePath).Should().BeTrue();
        _repository.Git(lane.WorktreePath, "rev-parse", "--abbrev-ref", "HEAD").Trim().Should().Be("lf/fix-login");
        using var verify = CreateDatabase();
        (await verify.Lanes.ForRepository(repository.Id).ToListAsync(CurrentCancellationToken)).Should().ContainSingle().Which.Should().Be(lane);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Fix")]
    [InlineData("-fix")]
    [InlineData("fix/login")]
    [InlineData("fix login")]
    public async Task CreateAsync_Should_ThrowInvalidLaneName_When_NameIsNotASlug(string name)
    {
        var repository = await AddGitRepositoryAsync();

        var act = () => CreateLaneAsync(repository, name);

        await act.Should().ThrowAsync<InvalidLaneNameException>();
    }

    [Fact]
    public async Task CreateAsync_Should_ThrowLaneAlreadyExists_When_LaneNameIsUsed()
    {
        var repository = await AddGitRepositoryAsync();
        await CreateLaneAsync(repository, "one");

        var act = () => CreateLaneAsync(repository, "one");

        await act.Should().ThrowAsync<LaneAlreadyExistsException>();
    }

    [Fact]
    public async Task CreateAsync_Should_ThrowLaneAlreadyExists_When_BranchExistsAlready()
    {
        var repository = await AddGitRepositoryAsync();
        _repository.CreateBranch("lf/taken");

        var act = () => CreateLaneAsync(repository, "taken");

        await act.Should().ThrowAsync<LaneAlreadyExistsException>();
    }

    [Fact]
    public async Task CreateAsync_Should_UseDifferentWorktreeFolders_When_RepositoriesHaveTheSameName()
    {
        var firstRepository = await AddGitRepositoryAsync();
        using var secondGitRepository = GitTestRepository.Create();
        var secondRepository = await AddAsync(
            database => database.Repositories,
            new StoredRepository(Guid.NewGuid(), secondGitRepository.Path, firstRepository.Name, "main", DateTimeOffset.UtcNow));

        var firstLane = await CreateLaneAsync(firstRepository, "first");
        var secondLane = await CreateLaneAsync(secondRepository, "second");

        Path.GetDirectoryName(firstLane.WorktreePath).Should().NotBe(Path.GetDirectoryName(secondLane.WorktreePath));
        firstLane.WorktreePath.Should().Contain($"repo-{firstRepository.Id:N}");
        secondLane.WorktreePath.Should().Contain($"repo-{secondRepository.Id:N}");
    }

    [Fact]
    public async Task RemoveAsync_Should_RemoveWorktreeBranchAndStoredLane()
    {
        var repository = await AddGitRepositoryAsync();
        var lane = await CreateLaneAsync(repository, "temporary");

        await RemoveLaneAsync(repository, lane);

        Directory.Exists(lane.WorktreePath).Should().BeFalse();
        _repository.Git(null, "branch", "--list", lane.Branch).Should().BeEmpty();
        using var verify = CreateDatabase();
        (await verify.Lanes.FindAsync(lane.Id, CurrentCancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_Should_CheckOutFiles_When_LanePathsExceed260Characters()
    {
        var relativePath = Path.Combine([.. Enumerable.Repeat(new string('d', 60), 4), "deep.txt"]);
        _repository.WriteFile(relativePath, "deep");
        _repository.Git(null, "-c", "core.longpaths=true", "add", "--all");
        _repository.Git(null, "-c", "core.longpaths=true", "commit", "--quiet", "--message", "Deep");
        var repository = await AddGitRepositoryAsync();

        var lane = await CreateLaneAsync(repository, "deep");

        var deepFile = Path.Combine(lane.WorktreePath, relativePath);
        deepFile.Length.Should().BeGreaterThan(260);
        File.ReadAllText(deepFile).Should().Be("deep");

        await RemoveLaneAsync(repository, lane);

        Directory.Exists(lane.WorktreePath).Should().BeFalse();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _repository.Dispose();
        }
    }

    private Task<StoredRepository> AddGitRepositoryAsync() =>
        AddAsync(
            database => database.Repositories,
            new StoredRepository(Guid.NewGuid(), _repository.Path, "repo", "main", DateTimeOffset.UtcNow));

    private async Task<StoredLane> CreateLaneAsync(StoredRepository repository, string name)
    {
        using var database = CreateDatabase();
        return await CreateManager(database).CreateAsync(repository, name, CurrentCancellationToken);
    }

    private async Task RemoveLaneAsync(StoredRepository repository, StoredLane lane)
    {
        using var database = CreateDatabase();
        await CreateManager(database).RemoveAsync(repository, lane, CurrentCancellationToken);
    }

    private LaneManager CreateManager(ILaneforgeDatabase database)
    {
        var git = TestPlatform.GitRunner();
        return new LaneManager(
            TestPlatform.WorktreeManager(git),
            TestPlatform.GitReader(git),
            database,
            Options.Create(new LaneOptions { WorktreeRoot = Path.Combine(_repository.RootPath, "lanes") }),
            TimeProvider.System);
    }
}
