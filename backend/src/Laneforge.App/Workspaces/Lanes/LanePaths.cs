using Laneforge.Common.Abstraction.Paths;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Lanes;

[SingletonService]
internal sealed class LanePaths(ILaneforgeDirectories directories, IOptions<LaneOptions> options)
{
    public string BranchFor(string laneName) => options.Value.BranchPrefix + laneName;

    public string WorktreeFor(RepositoryRecord repository, string laneName) =>
        Path.Combine(directories.Worktrees, $"{Path.GetFileName(Path.TrimEndingDirectorySeparator(repository.Path))}-{repository.Id:N}", laneName);
}
