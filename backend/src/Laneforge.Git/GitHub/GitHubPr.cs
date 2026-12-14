using System.Globalization;
using System.Text.Json;

namespace Laneforge.Git.GitHub;

internal sealed class GitHubPr(GitHubProcess process, GitHubExecutable executable, IBufferPool bufferPool, string path, string? executablePath) : IGitHubPr
{
    private const string Fields = "number,title,url,state,isDraft,reviewDecision,mergeable,statusCheckRollup";

    public async Task<GitHubPullRequest?> ViewForBranchAsync(string branch, CancellationToken cancellationToken)
    {
        var gh = await RequireExecutableAsync(cancellationToken);
        using (var output = await process.RunAsync(GhCommand.PrView, gh, path, ["pr", "view", branch, "--json", Fields], ReadOnlyMemory<byte>.Empty, cancellationToken))
        {
            if (output.ExitCode == 0)
            {
                var json = Deserialize(GhCommand.PrView, output, GitHubJsonContext.Default.GhPullRequestJson);
                return json is null ? null : GitHubPullRequestMapper.Map(json);
            }

            if (!GitHubErrors.IsNoPullRequest(output.StandardError))
            {
                throw GitHubErrors.Classify(GhCommand.PrView, gh, output.ExitCode, output.StandardError, null);
            }
        }

        using var list = await process.RunAsync(
            GhCommand.PrList,
            gh,
            path,
            ["pr", "list", "--head", branch, "--state", "all", "--json", Fields, "--limit", "1"],
            ReadOnlyMemory<byte>.Empty,
            cancellationToken);
        if (list.ExitCode != 0)
        {
            throw GitHubErrors.Classify(GhCommand.PrList, gh, list.ExitCode, list.StandardError, null);
        }

        var found = Deserialize(GhCommand.PrList, list, GitHubJsonContext.Default.IReadOnlyListGhPullRequestJson);
        return found is { Count: > 0 } ? GitHubPullRequestMapper.Map(found[0]) : null;
    }

    public async Task<GitHubPullRequestCreated> CreateAsync(GitHubPullRequestCreate request, CancellationToken cancellationToken)
    {
        if (await ViewForBranchAsync(request.HeadBranch, cancellationToken) is { State: GitHubPullRequestState.Open } existing)
        {
            return new GitHubPullRequestCreated(existing.Number, existing.Url, true);
        }

        var gh = await RequireExecutableAsync(cancellationToken);
        using var body = GitInput.Text(bufferPool, request.Body);
        string[] arguments = request.Draft
            ? ["pr", "create", "--base", request.BaseBranch, "--head", request.HeadBranch, "--title", request.Title, "--body-file", "-", "--draft"]
            : ["pr", "create", "--base", request.BaseBranch, "--head", request.HeadBranch, "--title", request.Title, "--body-file", "-"];
        using var output = await process.RunAsync(GhCommand.PrCreate, gh, path, arguments, body.Written, cancellationToken);
        if (output.ExitCode != 0)
        {
            throw GitHubErrors.Classify(GhCommand.PrCreate, gh, output.ExitCode, output.StandardError, null);
        }

        var url = GitHubUrls.LastUrl(output.Span) ?? throw new GitHubCommandException(GhCommand.PrCreate, output.ExitCode, "No pull request URL was returned.");
        return new GitHubPullRequestCreated(GitHubUrls.NumberFromUrl(url), url, false);
    }

    public async Task MergeAsync(int number, GitHubMergeMethod method, CancellationToken cancellationToken)
    {
        var gh = await RequireExecutableAsync(cancellationToken);
        var flag = method switch
        {
            GitHubMergeMethod.Squash => "--squash",
            GitHubMergeMethod.Rebase => "--rebase",
            _ => "--merge"
        };
        using var output = await process.RunAsync(
            GhCommand.PrMerge,
            gh,
            path,
            ["pr", "merge", number.ToString(CultureInfo.InvariantCulture), flag],
            ReadOnlyMemory<byte>.Empty,
            cancellationToken);
        if (output.ExitCode != 0)
        {
            throw GitHubErrors.Classify(GhCommand.PrMerge, gh, output.ExitCode, output.StandardError, number);
        }
    }

    private static T? Deserialize<T>(GhCommand command, GitOutput output, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type)
    {
        try
        {
            return JsonSerializer.Deserialize(output.Span, type);
        }
        catch (JsonException exception)
        {
            throw new GitHubCommandException(command, output.ExitCode, $"Unexpected gh output: {exception.Message}");
        }
    }

    private async Task<string> RequireExecutableAsync(CancellationToken cancellationToken) =>
        (await executable.FindAsync(executablePath, cancellationToken)).Path ?? throw GitHubErrors.CliMissing();
}
