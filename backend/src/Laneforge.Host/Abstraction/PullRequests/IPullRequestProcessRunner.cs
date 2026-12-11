using Laneforge.Host.Features.LaneGit.Models;

namespace Laneforge.Host.Abstraction.PullRequests;

internal interface IPullRequestProcessRunner
{
    Task<PullRequestProcessResult> RunAsync(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken);
}
