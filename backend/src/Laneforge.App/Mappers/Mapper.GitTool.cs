using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Git.Models.Installation;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static GitToolContract Map(GitInstallation git) =>
        new(Map(git.Readiness), git.ExecutablePath, git.Version?.ToString(), git.MinimumVersion.ToString(), Map(git.Message));
}
