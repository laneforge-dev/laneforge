using System.Text.Json;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.LaneGit.Models;
using Laneforge.Host.Features.Settings.Options;

namespace Laneforge.Host.Features.LaneGit.Services;

[SingletonService]
internal sealed class GitHubCli(
    IGitCommandRunner git,
    IPullRequestProcessRunner processes,
    IAgentExecutableLocator executableLocator,
    IOptions<GitHubCliOptions> options)
{
    public const string NoGitHubRemoteMessage = "Pull requests need a GitHub remote. This repository's origin isn't on GitHub.";
    public const string CliMissingMessage = "Install the GitHub CLI ('gh') and make it available to Laneforge.";
    public const string SignedOutMessage = "Run 'gh auth login' in a terminal, then try again.";

    private const string PullRequestQuery =
        "query($owner:String!,$repo:String!,$head:String!){repository(owner:$owner,name:$repo){"
        + "pullRequests(headRefName:$head,first:1,orderBy:{field:CREATED_AT,direction:DESC}){nodes{"
        + "number title url state isDraft reviewDecision mergeable "
        + "commits(last:1){nodes{commit{statusCheckRollup{state}}}}}}}}";

    public async Task<GitHubAccess> GetAccessAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var remote = await git.ExecuteAsync(
            worktreePath,
            ["config", "--get", "remote.origin.url"],
            null,
            cancellationToken);
        if (remote.ExitCode != 0 || !remote.StandardOutput.Contains("github.com", StringComparison.OrdinalIgnoreCase))
        {
            return new GitHubAccess(GitHubAvailabilityContract.NoGitHubRemote, null, NoGitHubRemoteMessage);
        }

        var executable = executableLocator.TryResolve(GitHubCliOptions.ExecutableName, options.Value.ExecutablePath);
        if (executable is null)
        {
            return new GitHubAccess(GitHubAvailabilityContract.CliMissing, null, CliMissingMessage);
        }

        var version = await processes.RunAsync(executable, worktreePath, ["--version"], cancellationToken);
        if (!version.Started || version.ExitCode != 0)
        {
            return new GitHubAccess(GitHubAvailabilityContract.CliMissing, null, CliMissingMessage);
        }

        var auth = await processes.RunAsync(executable, worktreePath, ["auth", "status"], cancellationToken);
        return auth.ExitCode == 0
            ? new GitHubAccess(GitHubAvailabilityContract.Available, executable, null)
            : new GitHubAccess(GitHubAvailabilityContract.SignedOut, executable, SignedOutMessage);
    }

    public async Task<(LanePullRequestContract? PullRequest, string? Error)> FindPullRequestAsync(
        string executable,
        string worktreePath,
        string branch,
        CancellationToken cancellationToken)
    {
        var result = await processes.RunAsync(
            executable,
            worktreePath,
            ["api", "graphql", "-f", $"query={PullRequestQuery}", "-F", "owner={owner}", "-F", "repo={repo}", "-f", $"head={branch}"],
            cancellationToken);
        if (result.ExitCode != 0)
        {
            return (null, FirstLine(result.StandardError) ?? "The GitHub CLI could not read the pull request.");
        }

        try
        {
            return (ParsePullRequest(result.StandardOutput), null);
        }
        catch (JsonException)
        {
            return (null, "The GitHub CLI returned an unexpected answer.");
        }
    }

    public async Task<string?> MergeAsync(
        string executable,
        string worktreePath,
        int number,
        PullRequestMergeMethodContract method,
        CancellationToken cancellationToken)
    {
        var mergeMethod = method switch
        {
            PullRequestMergeMethodContract.Squash => "squash",
            PullRequestMergeMethodContract.Rebase => "rebase",
            _ => "merge"
        };
        var result = await processes.RunAsync(
            executable,
            worktreePath,
            ["api", "--method", "PUT", $"repos/{{owner}}/{{repo}}/pulls/{number}/merge", "-f", $"merge_method={mergeMethod}"],
            cancellationToken);
        return result.ExitCode == 0 ? null : FirstLine(result.StandardError) ?? "GitHub refused to merge the pull request.";
    }

    internal static LanePullRequestContract? ParsePullRequest(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("data", out var data)
            || !data.TryGetProperty("repository", out var repository)
            || repository.ValueKind != JsonValueKind.Object
            || !repository.TryGetProperty("pullRequests", out var pullRequests)
            || !pullRequests.TryGetProperty("nodes", out var nodes)
            || nodes.GetArrayLength() == 0)
        {
            return null;
        }

        var node = nodes[0];
        return new LanePullRequestContract(
            node.GetProperty("number").GetInt32(),
            StringOf(node, "title") ?? string.Empty,
            StringOf(node, "url") ?? string.Empty,
            StringOf(node, "state") switch
            {
                "MERGED" => PullRequestStateContract.Merged,
                "CLOSED" => PullRequestStateContract.Closed,
                _ => PullRequestStateContract.Open
            },
            node.TryGetProperty("isDraft", out var draft) && draft.ValueKind == JsonValueKind.True,
            ChecksOf(node),
            StringOf(node, "reviewDecision") switch
            {
                "APPROVED" => PullRequestReviewContract.Approved,
                "CHANGES_REQUESTED" => PullRequestReviewContract.ChangesRequested,
                "REVIEW_REQUIRED" => PullRequestReviewContract.ReviewRequired,
                _ => PullRequestReviewContract.None
            },
            StringOf(node, "mergeable") switch
            {
                "MERGEABLE" => true,
                "CONFLICTING" => false,
                _ => null
            });
    }

    private static PullRequestChecksContract ChecksOf(JsonElement node)
    {
        if (!node.TryGetProperty("commits", out var commits)
            || !commits.TryGetProperty("nodes", out var nodes)
            || nodes.GetArrayLength() == 0
            || !nodes[0].TryGetProperty("commit", out var commit)
            || !commit.TryGetProperty("statusCheckRollup", out var rollup)
            || rollup.ValueKind != JsonValueKind.Object)
        {
            return PullRequestChecksContract.None;
        }

        return StringOf(rollup, "state") switch
        {
            "SUCCESS" => PullRequestChecksContract.Passing,
            "FAILURE" or "ERROR" => PullRequestChecksContract.Failing,
            "PENDING" or "EXPECTED" => PullRequestChecksContract.Pending,
            _ => PullRequestChecksContract.None
        };
    }

    private static string? StringOf(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? FirstLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
}
