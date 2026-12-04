using System.Net;
using Laneforge.Contracts.Features.Agents.Endpoints.CreatePullRequest;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.Repositories.Exceptions;
using Laneforge.Host.Features.Settings.Options;

namespace Laneforge.Host.Features.Agents.Endpoints.CreatePullRequest;

internal sealed class CreatePullRequestCommandHandler(
    ILaneforgeDatabase database,
    IPullRequestProcessRunner processes,
    IPathRules pathRules,
    IAgentExecutableLocator executableLocator,
    IOptions<GitHubCliOptions> gitHubCliOptions)
    : ICommandHandler<CreatePullRequestCommand, CreatePullRequestResponse>
{
    public async ValueTask<CreatePullRequestResponse> Handle(
        CreatePullRequestCommand command,
        CancellationToken cancellationToken)
    {
        if (!command.Confirmed)
        {
            throw Failure(
                "Confirmation required",
                "Confirm that the branch may be pushed and a GitHub pull request may be created.",
                ErrorCodes.PullRequestConfirmationRequired,
                HttpStatusCode.BadRequest);
        }

        var session = await database.AgentSessions.GetRequiredAsync(command.AgentId, cancellationToken);
        if (session.Kind != AgentSessionKind.Managed)
        {
            throw new AgentNotManagedException(command.AgentId);
        }

        if (session.RepositoryId is not { } repositoryId || session.LaneId is not { } laneId)
        {
            throw Failure(
                "Lane unavailable",
                "The managed agent is not attached to a repository lane.",
                ErrorCodes.PullRequestLaneUnavailable,
                HttpStatusCode.Conflict);
        }

        var repository = await database.Repositories.FindAsync(repositoryId, cancellationToken)
                         ?? throw new RepositoryNotFoundException(repositoryId);
        var lane = await database.Lanes.FindAsync(laneId, cancellationToken);
        if (lane is null || lane.RepositoryId != repository.Id
                         || !pathRules.AreSame(Path.GetFullPath(session.Cwd), Path.GetFullPath(lane.WorktreePath)))
        {
            throw Failure(
                "Lane unavailable",
                "The agent lane no longer matches its registered repository worktree.",
                ErrorCodes.PullRequestLaneUnavailable,
                HttpStatusCode.Conflict);
        }

        var status = await RunGit(lane.WorktreePath, ["status", "--porcelain"], cancellationToken);
        if (status.ExitCode != 0 || !string.IsNullOrWhiteSpace(status.StandardOutput))
        {
            throw Failure(
                "Working tree is not clean",
                "Commit or discard every lane change before creating a pull request.",
                ErrorCodes.PullRequestWorkingTreeDirty,
                HttpStatusCode.Conflict);
        }

        var branch = await RunGit(lane.WorktreePath, ["branch", "--show-current"], cancellationToken);
        if (branch.ExitCode != 0
            || !string.Equals(branch.StandardOutput.Trim(), lane.Branch, StringComparison.Ordinal)
            || string.Equals(lane.Branch, repository.BaseBranch, StringComparison.Ordinal))
        {
            throw Failure(
                "Lane branch is invalid",
                "The worktree must be on its registered non-base branch.",
                ErrorCodes.PullRequestBranchInvalid,
                HttpStatusCode.Conflict);
        }

        var commits = await RunGit(
            lane.WorktreePath,
            ["rev-list", "--count", $"{repository.BaseBranch}..HEAD"],
            cancellationToken);
        if (commits.ExitCode != 0 || !int.TryParse(commits.StandardOutput.Trim(), out var commitCount) || commitCount < 1)
        {
            throw Failure(
                "No committed changes",
                $"The lane needs at least one commit beyond '{repository.BaseBranch}'.",
                ErrorCodes.PullRequestNoCommits,
                HttpStatusCode.Conflict);
        }

        var remote = await RunGit(lane.WorktreePath, ["remote", "get-url", "origin"], cancellationToken);
        if (remote.ExitCode != 0 || string.IsNullOrWhiteSpace(remote.StandardOutput))
        {
            throw Failure(
                "Git remote unavailable",
                "The repository needs an 'origin' remote before Laneforge can push the lane.",
                ErrorCodes.PullRequestRemoteUnavailable,
                HttpStatusCode.FailedDependency);
        }

        var baseBranch = await RunGit(
            lane.WorktreePath,
            ["rev-parse", "--verify", $"refs/remotes/origin/{repository.BaseBranch}"],
            cancellationToken);
        if (baseBranch.ExitCode != 0)
        {
            throw Failure(
                "Remote base branch unavailable",
                $"The remote base branch 'origin/{repository.BaseBranch}' is not available locally.",
                ErrorCodes.PullRequestBaseBranchUnavailable,
                HttpStatusCode.Conflict);
        }

        var gitHubCli = executableLocator.TryResolve(GitHubCliOptions.ExecutableName, gitHubCliOptions.Value.ExecutablePath)
                        ?? throw GitHubCliUnavailable();
        var version = await processes.RunAsync(gitHubCli, lane.WorktreePath, ["--version"], cancellationToken);
        if (!version.Started || version.ExitCode != 0)
        {
            throw GitHubCliUnavailable();
        }

        var auth = await processes.RunAsync(gitHubCli, lane.WorktreePath, ["auth", "status"], cancellationToken);
        if (auth.ExitCode != 0)
        {
            throw Failure(
                "GitHub authentication required",
                "Run 'gh auth login' before creating a pull request.",
                ErrorCodes.PullRequestGitHubAuthenticationRequired,
                HttpStatusCode.FailedDependency);
        }

        var push = await RunGit(lane.WorktreePath, ["push", "--set-upstream", "origin", lane.Branch], cancellationToken);
        if (push.ExitCode != 0)
        {
            throw Failure(
                "Branch push failed",
                "Git could not push the lane branch to 'origin'. No pull request was created.",
                ErrorCodes.PullRequestPushFailed,
                HttpStatusCode.BadGateway);
        }

        var created = await processes.RunAsync(
            gitHubCli,
            lane.WorktreePath,
            ["pr", "create", "--base", repository.BaseBranch, "--head", lane.Branch, "--title", command.Title, "--body", command.Body],
            cancellationToken);
        if (created.ExitCode != 0
            || !Uri.TryCreate(created.StandardOutput.Trim(), UriKind.Absolute, out var url)
            || url.Scheme is not ("http" or "https"))
        {
            throw Failure(
                "Pull request creation failed",
                "The GitHub CLI did not create a pull request. The branch remains pushed.",
                ErrorCodes.PullRequestCreateFailed,
                HttpStatusCode.BadGateway);
        }

        return new CreatePullRequestResponse(url.AbsoluteUri);
    }

    private Task<PullRequestProcessResult> RunGit(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        processes.RunAsync("git", workingDirectory, arguments, cancellationToken);

    private static PullRequestException GitHubCliUnavailable() => Failure(
        "GitHub CLI unavailable",
        "Install the GitHub CLI ('gh') and make it available to Laneforge.",
        ErrorCodes.PullRequestGitHubCliUnavailable,
        HttpStatusCode.FailedDependency);

    private static PullRequestException Failure(
        string title,
        string message,
        string errorCode,
        HttpStatusCode statusCode) => new(title, message, errorCode, statusCode);
}
