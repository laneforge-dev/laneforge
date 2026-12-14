namespace Laneforge.Git.Repositories;

internal static class GitRevisions
{
    private static readonly string[] Head = ["rev-parse", "--verify", "--quiet", "HEAD"];

    private static readonly string[] ShowCurrent = ["branch", "--show-current"];

    private const GitExitCodes Verify = GitExitCodes.Zero | GitExitCodes.One | GitExitCodes.OneTwentyEight;

    public static Task<string?> HeadAsync(GitContext context, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.RevParse, Head, Verify, cancellationToken);

    public static Task<string?> ResolveCommitAsync(GitContext context, string revision, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.RevParse, GitArguments.VerifyCommit(revision), Verify, cancellationToken);

    public static Task<string?> ResolveAsync(GitContext context, string reference, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.RevParse, GitArguments.Verify(reference), Verify, cancellationToken);

    public static async Task<string> ResolveRequiredAsync(GitContext context, string revision, CancellationToken cancellationToken) =>
        await ResolveCommitAsync(context, revision, cancellationToken) ?? throw new GitRevisionNotFoundException(revision);

    public static Task<string?> CurrentBranchAsync(GitContext context, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.BranchShowCurrent, ShowCurrent, cancellationToken);

    public static async Task<IReadOnlyList<string>> ParentsAsync(GitContext context, string resolved, CancellationToken cancellationToken)
    {
        var words = await context.ReadAsync<WordsParser, IReadOnlyList<string>>(
            GitCommand.RevList,
            ["rev-list", "--parents", "--max-count=1", resolved, "--"],
            cancellationToken);
        if (words.Count == 0)
        {
            return [];
        }

        var parents = new string[words.Count - 1];
        for (var index = 1; index < words.Count; index++)
        {
            parents[index - 1] = words[index];
        }

        return parents;
    }

    public static async Task<bool> IsAncestorOrSameAsync(GitContext context, string ancestor, string descendant, CancellationToken cancellationToken)
    {
        using var output = await context.ReadAsync(GitCommand.MergeBase, ["merge-base", "--is-ancestor", ancestor, descendant], GitExitCodes.ZeroOrOne, cancellationToken);
        return output.ExitCode == 0;
    }

    public static Task<GitDivergence> DivergenceAsync(GitContext context, string baseRevision, string headRevision, CancellationToken cancellationToken) =>
        context.ReadAsync<LeftRightCountParser, GitDivergence>(
            GitCommand.RevList,
            ["rev-list", "--left-right", "--count", $"{baseRevision}...{headRevision}"],
            cancellationToken);
}
