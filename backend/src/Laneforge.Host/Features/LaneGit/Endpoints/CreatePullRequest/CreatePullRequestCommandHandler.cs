using System.Net;
using Laneforge.Contracts.Features.LaneGit.Endpoints.CreatePullRequest;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Core.Git.Models;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.LaneGit.Exceptions;
using Laneforge.Host.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.LaneGit.Endpoints.CreatePullRequest;

internal sealed class CreatePullRequestCommandHandler(
    LaneGitService lanes,
    GitHubCli gitHub,
    IGitCommandRunner git,
    IPullRequestProcessRunner processes,
    LaneGitLocks locks,
    ConflictRadarService radarService)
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

        var target = await lanes.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        CreatePullRequestResponse response;
        using (await locks.AcquireAsync(target.WorktreePath, cancellationToken))
        {
            await lanes.EnsureIdleAsync(target, cancellationToken);
            response = await CreateAsync(command, target, cancellationToken);
        }

        await radarService.RefreshAsync(target.Repository.ToRadarRepository(), cancellationToken);
        return response;
    }

    private async Task<CreatePullRequestResponse> CreateAsync(
        CreatePullRequestCommand command,
        LaneGitTarget target,
        CancellationToken cancellationToken)
    {
        var repository = target.Repository;
        var worktree = target.WorktreePath;
        var status = await RunGit(worktree, ["status", "--porcelain"], cancellationToken);
        if (status.ExitCode != 0 || !string.IsNullOrWhiteSpace(status.StandardOutput))
        {
            throw Failure(
                "Working tree is not clean",
                "Commit or discard every lane change before creating a pull request.",
                ErrorCodes.PullRequestWorkingTreeDirty,
                HttpStatusCode.Conflict);
        }

        var branch = await RunGit(worktree, ["branch", "--show-current"], cancellationToken);
        if (branch.ExitCode != 0
            || !string.Equals(branch.StandardOutput.Trim(), target.Branch, StringComparison.Ordinal)
            || string.Equals(target.Branch, repository.BaseBranch, StringComparison.Ordinal))
        {
            throw Failure(
                "Lane branch is invalid",
                "The worktree must be on its lane branch, not the base branch.",
                ErrorCodes.PullRequestBranchInvalid,
                HttpStatusCode.Conflict);
        }

        var commits = await RunGit(worktree, ["rev-list", "--count", $"{repository.BaseBranch}..HEAD"], cancellationToken);
        if (commits.ExitCode != 0 || !int.TryParse(commits.StandardOutput.Trim(), out var commitCount) || commitCount < 1)
        {
            throw Failure(
                "No committed changes",
                $"The lane needs at least one commit beyond '{repository.BaseBranch}'.",
                ErrorCodes.PullRequestNoCommits,
                HttpStatusCode.Conflict);
        }

        var access = await gitHub.GetAccessAsync(worktree, cancellationToken);
        if (!access.IsAvailable)
        {
            throw access.Availability switch
            {
                GitHubAvailabilityContract.NoGitHubRemote => Failure(
                    "GitHub remote unavailable",
                    GitHubCli.NoGitHubRemoteMessage,
                    ErrorCodes.PullRequestRemoteUnavailable,
                    HttpStatusCode.FailedDependency),
                GitHubAvailabilityContract.SignedOut => Failure(
                    "GitHub authentication required",
                    GitHubCli.SignedOutMessage,
                    ErrorCodes.PullRequestGitHubAuthenticationRequired,
                    HttpStatusCode.FailedDependency),
                _ => Failure(
                    "GitHub CLI unavailable",
                    GitHubCli.CliMissingMessage,
                    ErrorCodes.PullRequestGitHubCliUnavailable,
                    HttpStatusCode.FailedDependency)
            };
        }

        var baseBranch = await RunGit(worktree, ["rev-parse", "--verify", $"refs/remotes/origin/{repository.BaseBranch}"], cancellationToken);
        if (baseBranch.ExitCode != 0)
        {
            throw Failure(
                "Remote base branch unavailable",
                $"The remote base branch 'origin/{repository.BaseBranch}' is not available locally.",
                ErrorCodes.PullRequestBaseBranchUnavailable,
                HttpStatusCode.Conflict);
        }

        var push = await RunGit(worktree, ["push", "--set-upstream", "origin", target.Branch], cancellationToken);
        if (push.ExitCode != 0)
        {
            throw Failure(
                "Branch push failed",
                $"Git could not push the lane branch to 'origin'. No pull request was created. {push.StandardError.Trim()}".Trim(),
                ErrorCodes.PullRequestPushFailed,
                HttpStatusCode.BadGateway);
        }

        List<string> arguments =
            ["pr", "create", "--base", repository.BaseBranch, "--head", target.Branch, "--title", command.Title, "--body", command.Body];
        if (command.Draft)
        {
            arguments.Add("--draft");
        }

        var created = await processes.RunAsync(access.Executable!, worktree, arguments, cancellationToken);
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

    private Task<GitCommandResult> RunGit(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        git.ExecuteAsync(workingDirectory, arguments, null, cancellationToken);

    private static PullRequestException Failure(
        string title,
        string message,
        string errorCode,
        HttpStatusCode statusCode) => new(title, message, errorCode, statusCode);
}
