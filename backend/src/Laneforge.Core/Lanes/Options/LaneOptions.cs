using System.ComponentModel.DataAnnotations;

namespace Laneforge.Core.Lanes.Options;

internal sealed class LaneOptions
{
    public const string Section = nameof(LaneOptions);

    [Required]
    public string WorktreeRoot { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".laneforge",
        "worktrees");

    [Required]
    public string BranchPrefix { get; set; } = "lf/";
}
