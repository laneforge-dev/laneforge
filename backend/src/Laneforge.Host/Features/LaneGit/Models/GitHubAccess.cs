using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Models;

internal sealed record GitHubAccess(GitHubAvailabilityContract Availability, string? Executable, string? Message)
{
    public bool IsAvailable => Availability == GitHubAvailabilityContract.Available && Executable is not null;
}
