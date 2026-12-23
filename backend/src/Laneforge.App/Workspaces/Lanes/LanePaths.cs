using System.Globalization;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Lanes;

[SingletonService]
internal sealed class LanePaths(ILaneforgeDirectories directories, IOptions<LaneOptions> options)
{
    private const int MaxFolderAttempts = 1000;

    public string BranchPrefix => options.Value.BranchPrefix;

    public string BranchFor(string slug) => options.Value.BranchPrefix + slug;

    public string WorktreeFor(RepositoryRecord repository, string folder) =>
        Path.Combine(directories.Worktrees, $"{Path.GetFileName(Path.TrimEndingDirectorySeparator(repository.Path))}-{repository.Id:N}", folder);

    public string FreeWorktreeFor(RepositoryRecord repository, string branch, IReadOnlySet<string> takenPaths)
    {
        var folder = LaneBranchNames.FolderOf(branch, options.Value.BranchPrefix);
        var path = WorktreeFor(repository, folder);
        for (var attempt = 2; attempt < MaxFolderAttempts && IsTaken(path, takenPaths); attempt++)
        {
            path = WorktreeFor(repository, string.Create(CultureInfo.InvariantCulture, $"{folder}-{attempt}"));
        }

        return path;
    }

    private static bool IsTaken(string path, IReadOnlySet<string> takenPaths) =>
        takenPaths.Contains(path) || Directory.Exists(path) || File.Exists(path);
}
