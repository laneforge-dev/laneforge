using System.Text;

namespace Laneforge.App.Workspaces.LaneGit;

internal static class ConflictPrompt
{
    public static string ForPull(string upstream, IReadOnlyList<string> files) => Build($"Pull {upstream} into this branch", files);

    public static string ForUpdate(string baseBranch, IReadOnlyList<string> files) => Build($"Merge {baseBranch} into this branch", files);

    private static string Build(string action, IReadOnlyList<string> files)
    {
        var builder = new StringBuilder();
        builder.Append(action).Append(" and resolve the merge conflicts in these files:").Append('\n');
        foreach (var file in files)
        {
            builder.Append("- ").Append(file).Append('\n');
        }

        builder.Append("Keep the intent of both sides, run the relevant tests, and commit the merge.");
        return builder.ToString();
    }
}
