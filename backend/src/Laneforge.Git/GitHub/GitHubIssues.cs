using System.Globalization;

namespace Laneforge.Git.GitHub;

internal sealed class GitHubIssues(GitHubProcess process, GitHubExecutable executable, string path, string? executablePath) : IGitHubIssues
{
    private const string Fields = "number,id,title,body,url,labels";
    private const string ListLimit = "500";

    public async Task<IReadOnlyList<GitHubIssue>> ListOpenAsync(CancellationToken cancellationToken)
    {
        var gh = await RequireExecutableAsync(cancellationToken);
        using var output = await process.RunAsync(
            GhCommand.IssueList,
            gh,
            path,
            ["issue", "list", "--state", "open", "--limit", ListLimit, "--json", Fields],
            ReadOnlyMemory<byte>.Empty,
            cancellationToken);
        if (output.ExitCode != 0)
        {
            throw GitHubErrors.Classify(GhCommand.IssueList, gh, output.ExitCode, output.StandardError, null);
        }

        return GitHubIssueMapper.Map(GitHubOutputJson.Read(GhCommand.IssueList, output, GitHubJsonContext.Default.IReadOnlyListGhIssueJson));
    }

    public async Task<GitHubIssue?> GetAsync(int number, CancellationToken cancellationToken)
    {
        var gh = await RequireExecutableAsync(cancellationToken);
        using var output = await process.RunAsync(
            GhCommand.IssueView,
            gh,
            path,
            ["issue", "view", number.ToString(CultureInfo.InvariantCulture), "--json", Fields],
            ReadOnlyMemory<byte>.Empty,
            cancellationToken);
        if (output.ExitCode != 0)
        {
            if (GitHubErrors.IsNoIssue(output.StandardError))
            {
                return null;
            }

            throw GitHubErrors.Classify(GhCommand.IssueView, gh, output.ExitCode, output.StandardError, null);
        }

        var json = GitHubOutputJson.Read(GhCommand.IssueView, output, GitHubJsonContext.Default.GhIssueJson);
        return json is null ? null : GitHubIssueMapper.Map(json);
    }

    private async Task<string> RequireExecutableAsync(CancellationToken cancellationToken) =>
        (await executable.FindAsync(executablePath, cancellationToken)).Path ?? throw GitHubErrors.CliMissing();
}
