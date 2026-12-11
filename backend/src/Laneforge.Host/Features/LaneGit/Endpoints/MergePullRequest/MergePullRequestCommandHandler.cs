using System.Net;
using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Abstraction.PullRequests;
using Laneforge.Host.Features.LaneGit.Exceptions;
using Laneforge.Host.Features.LaneGit.Services;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergePullRequest;

internal sealed class MergePullRequestCommandHandler(
    LaneGitService lanes,
    GitHubCli gitHub,
    IPullRequestProcessRunner processes,
    LaneGitLocks locks,
    ConflictRadarService radarService,
    ILaneforgeDatabase database,
    TimeProvider timeProvider)
    : ICommandHandler<MergePullRequestCommand, LaneGitResultContract>
{
    public async ValueTask<LaneGitResultContract> Handle(MergePullRequestCommand command, CancellationToken cancellationToken)
    {
        var target = await lanes.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        string output;
        using (await locks.AcquireAsync(target.WorktreePath, cancellationToken))
        {
            await lanes.EnsureIdleAsync(target, cancellationToken);
            var access = await gitHub.GetAccessAsync(target.WorktreePath, cancellationToken);
            if (!access.IsAvailable)
            {
                throw new PullRequestException(
                    "GitHub unavailable",
                    access.Message ?? GitHubCli.CliMissingMessage,
                    access.Availability == GitHubAvailabilityContract.SignedOut
                        ? ErrorCodes.PullRequestGitHubAuthenticationRequired
                        : ErrorCodes.PullRequestGitHubCliUnavailable,
                    HttpStatusCode.FailedDependency);
            }

            var (pullRequest, _) = await gitHub.FindPullRequestAsync(
                access.Executable!,
                target.WorktreePath,
                target.Branch,
                cancellationToken);
            if (pullRequest is not { State: PullRequestStateContract.Open })
            {
                throw new PullRequestException(
                    "No open pull request",
                    $"Lane '{target.Lane.Name}' has no open pull request.",
                    ErrorCodes.PullRequestNotFound,
                    HttpStatusCode.NotFound);
            }

            var error = await gitHub.MergeAsync(
                access.Executable!,
                target.WorktreePath,
                pullRequest.Number,
                command.Method,
                cancellationToken);
            if (error is not null)
            {
                throw new PullRequestException(
                    "Pull request not merged",
                    error,
                    ErrorCodes.PullRequestMergeFailed,
                    HttpStatusCode.BadGateway);
            }

            await database.MarkMergedAsync(target.Repository.Id, target.Branch, timeProvider.GetUtcNow(), cancellationToken);
            output = $"Merged pull request #{pullRequest.Number}.";
            if (command.DeleteBranch)
            {
                var deleted = await processes.RunAsync(
                    "git",
                    target.WorktreePath,
                    ["push", "origin", "--delete", target.Branch],
                    cancellationToken);
                output += deleted.ExitCode == 0
                    ? $" Deleted the remote branch '{target.Branch}'."
                    : $" The remote branch '{target.Branch}' could not be deleted: {deleted.StandardError.Trim()}";
            }
        }

        await radarService.RefreshAsync(target.Repository.ToRadarRepository(), cancellationToken);
        return new LaneGitResultContract(LaneGitOutcomeContract.Succeeded, output, [], false);
    }
}
