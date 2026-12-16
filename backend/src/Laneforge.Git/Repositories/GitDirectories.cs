using Laneforge.Git.Runtime;

namespace Laneforge.Git.Repositories;

[SingletonService]
internal sealed class GitDirectories
{
    private static readonly string[] WithTopLevel =
        ["rev-parse", "--path-format=absolute", "--git-dir", "--git-common-dir", "--is-bare-repository", "--show-toplevel"];

    private static readonly string[] WithoutTopLevel =
        ["rev-parse", "--path-format=absolute", "--git-dir", "--git-common-dir", "--is-bare-repository"];

    private readonly GitProcess _process;
    private readonly IPathRules _pathRules;
    private readonly GitDirectoriesParser _parser;
    private readonly IRuntimeCaches _caches;

    public GitDirectories(GitProcess process, IPathRules pathRules, GitDirectoriesParser parser, IRuntimeCaches caches)
    {
        _process = process;
        _pathRules = pathRules;
        _parser = parser;
        _caches = caches;
    }

    public ValueTask<GitDirectoryInfo> ResolveAsync(string path, CancellationToken cancellationToken) =>
        _caches.GetOrCreateAsync(new GitDirectoriesKey(_pathRules.Key(path)), this, static (key, self, token) => self.ReadAsync(key.Folder.Path, token), cancellationToken);

    public void Forget(string path) => _caches.Invalidate(new GitDirectoriesKey(_pathRules.Key(path)));

    private async Task<GitDirectoryInfo> ReadAsync(string path, CancellationToken cancellationToken)
    {
        var invocation = GitInvocation.Of(GitCommand.RevParse, path, WithTopLevel);
        using (var output = await _process.RunAsync(invocation, cancellationToken))
        {
            if (output.IsAccepted(GitExitCodes.Zero))
            {
                return GitParsing.Parse(_parser, GitCommand.RevParse, output.Span, output.ExitCode);
            }

            var kind = GitErrors.KindOf(GitCommand.RevParse, output.StandardError);
            if (kind != GitErrorKind.NotARepository || !output.StandardError.Contains("work tree", StringComparison.Ordinal))
            {
                throw GitErrors.Classify(invocation, kind, output.ExitCode, output.StandardError, output.TimedOut);
            }
        }

        using var bare = await _process.RunAsync(GitInvocation.Of(GitCommand.RevParse, path, WithoutTopLevel), cancellationToken);
        return bare.IsAccepted(GitExitCodes.Zero)
            ? GitParsing.Parse(_parser, GitCommand.RevParse, bare.Span, bare.ExitCode)
            : throw new NotAGitRepositoryException(path);
    }
}
