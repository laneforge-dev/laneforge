namespace Laneforge.Git.Repositories;

internal static class GitStatusReader
{
    private static readonly string[] OriginUrl = ["config", "--get", "remote.origin.url"];

    public static async Task<GitStatus> ReadAsync(GitContext context, GitStatusOptions options, CancellationToken cancellationToken)
    {
        var status = await context.ReadAsync<StatusParser, StatusParseResult>(GitCommand.Status, GitArguments.Status(true, true), cancellationToken);
        var operation = await OperationAsync(context, cancellationToken);
        var baseDivergence = options.BaseBranch is { } baseBranch ? await BaseDivergenceAsync(context, baseBranch, cancellationToken) : null;
        IReadOnlyList<string> subjects = options is { IncludeCommitSubjects: true, BaseBranch: { } subjectBase }
            ? await SubjectsAsync(context, subjectBase, cancellationToken)
            : [];
        var originUrl = options.IncludeOrigin ? await OriginUrlAsync(context, cancellationToken) : null;
        var markers = status.Conflicted.Count > 0
                      && await GitConflictMarkers.AnyAsync(context.Path, status.Conflicted, context.Services.BufferPool, cancellationToken);

        return new GitStatus(
            status.Branch,
            status.Head,
            baseDivergence,
            status.Upstream,
            originUrl,
            status.Files,
            operation,
            status.Conflicted,
            markers,
            subjects);
    }

    public static async Task<GitOperationKind> OperationAsync(GitContext context, CancellationToken cancellationToken)
    {
        var gitDirectory = (await context.Services.Directories.ResolveAsync(context.Path, cancellationToken)).GitDirectory;
        if (Directory.Exists(Path.Combine(gitDirectory, "rebase-merge")) || Directory.Exists(Path.Combine(gitDirectory, "rebase-apply")))
        {
            return GitOperationKind.Rebase;
        }

        return File.Exists(Path.Combine(gitDirectory, "MERGE_HEAD")) ? GitOperationKind.Merge : GitOperationKind.None;
    }

    private static async Task<GitDivergence?> BaseDivergenceAsync(GitContext context, string baseBranch, CancellationToken cancellationToken)
    {
        try
        {
            return await GitRevisions.DivergenceAsync(context, baseBranch, "HEAD", cancellationToken);
        }
        catch (LaneforgeException)
        {
            return null;
        }
    }

    private static async Task<IReadOnlyList<string>> SubjectsAsync(GitContext context, string baseBranch, CancellationToken cancellationToken)
    {
        try
        {
            return await context.ReadAsync<NulListParser, IReadOnlyList<string>>(
                GitCommand.Log,
                ["log", "--no-merges", "--reverse", "--format=%s%x00", $"{baseBranch}..HEAD", "--"],
                cancellationToken);
        }
        catch (LaneforgeException)
        {
            return [];
        }
    }

    private static async Task<string?> OriginUrlAsync(GitContext context, CancellationToken cancellationToken)
    {
        try
        {
            return await context.ReadAsync<SingleLineParser, string?>(GitCommand.ConfigGet, OriginUrl, GitExitCodes.ZeroOrOne, cancellationToken);
        }
        catch (LaneforgeException)
        {
            return null;
        }
    }
}
