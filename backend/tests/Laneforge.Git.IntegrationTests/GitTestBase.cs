namespace Laneforge.Git.IntegrationTests;

public abstract class GitTestBase : IDisposable
{
    protected GitTestBase()
    {
        Repository = GitTestRepository.Create();
        Harness = new GitHarness();
    }

    protected GitTestRepository Repository { get; }

    protected GitHarness Harness { get; set; }

    protected IGit Git => Harness.Git;

    protected IGitRepository Repo => Git.In(Repository.Path);

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public virtual void Dispose()
    {
        Harness.BufferPool.Outstanding.Should().Be(0, "every pooled buffer is returned");
        Harness.Dispose();
        Repository.Dispose();
        GC.SuppressFinalize(this);
    }
}
