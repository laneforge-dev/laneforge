namespace Laneforge.Git.Repositories;

[SingletonService]
internal sealed class GitServices(
    GitProcess process,
    GitRepositoryLocks locks,
    GitDirectories directories,
    IGitParserFactory parsers,
    IGitPlatform platform,
    IPathRules pathRules,
    IBufferPool bufferPool,
    TimeProvider timeProvider,
    IOptions<GitOptions> options)
{
    public GitProcess Process { get; } = process;

    public GitRepositoryLocks Locks { get; } = locks;

    public GitDirectories Directories { get; } = directories;

    public IGitParserFactory Parsers { get; } = parsers;

    public IGitPlatform Platform { get; } = platform;

    public IPathRules PathRules { get; } = pathRules;

    public IBufferPool BufferPool { get; } = bufferPool;

    public TimeProvider Time { get; } = timeProvider;

    public GitOptions Options { get; } = options.Value;
}
