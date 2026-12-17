namespace Laneforge.Git.Repositories;

internal sealed class GitRemoteCommands(GitContext context) : IGitRemotes
{
    public Task<string?> UrlAsync(string remote, CancellationToken cancellationToken) =>
        UrlAsync(context, remote, cancellationToken);

    public async Task<string?> DefaultBranchAsync(string remote, CancellationToken cancellationToken)
    {
        var reference = await context.ReadAsync<SingleLineParser, string?>(
            GitCommand.SymbolicRef,
            ["symbolic-ref", "--quiet", "--short", $"refs/remotes/{remote}/HEAD"],
            GitExitCodes.ZeroOrOne | GitExitCodes.OneTwentyEight,
            cancellationToken);
        var prefix = remote + "/";
        return reference is not null && reference.StartsWith(prefix, StringComparison.Ordinal) ? reference[prefix.Length..] : reference;
    }

    public Task FetchAsync(string remote, CancellationToken cancellationToken) =>
        context.ExecuteAsync(
            GitInvocation.Of(GitCommand.Fetch, context.Path, ["fetch", "--quiet", remote]).Against(new GitRemoteTarget(remote, null)),
            null,
            null,
            cancellationToken);

    public static Task<string?> UrlAsync(GitContext context, string remote, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.RemoteGetUrl, ["remote", "get-url", remote], GitExitCodes.ZeroOrTwo, cancellationToken);
}
