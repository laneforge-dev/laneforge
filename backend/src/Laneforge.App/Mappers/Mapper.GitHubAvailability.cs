using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static GitHubAvailabilityContract Map(GitHubAvailability availability) => availability switch
    {
        GitHubAvailability.Available => GitHubAvailabilityContract.Available,
        GitHubAvailability.NoGitHubRemote => GitHubAvailabilityContract.NoGitHubRemote,
        GitHubAvailability.SignedOut => GitHubAvailabilityContract.SignedOut,
        _ => GitHubAvailabilityContract.CliMissing
    };
}
