using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Abstraction.PullRequests;

internal interface IPullRequestProcessRunner
{
    Task<PullRequestProcessResult> RunAsync(
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken);
}
