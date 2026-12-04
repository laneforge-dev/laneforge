namespace Laneforge.Core.Lanes.Options;

[Option]
internal sealed class LaneOptions
{
    public string WorktreeRoot { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "worktrees");

    public string BranchPrefix { get; set; } = "lf/";
}
