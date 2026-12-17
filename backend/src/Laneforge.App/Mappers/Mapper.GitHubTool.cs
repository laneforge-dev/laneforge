using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static GitHubToolContract Map(GitHubInstallation gitHub) => new(gitHub.Found, gitHub.Version, gitHub.SignedIn, gitHub.Account);
}
