using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Insights;

internal static class SessionActivity
{
    public static IEnumerable<AgentUsage> Usages(CostSessionInput input)
    {
        for (var index = 0; index < input.Usages.Count; index++)
        {
            yield return input.Usages[index].Usage;
        }
    }

    public static IEnumerable<string> ReadFilePaths(CostSessionInput input)
    {
        for (var index = 0; index < input.Activity.Count; index++)
        {
            if (input.Activity[index] is { Kind: CostActivityKind.ToolStarted, ToolCategory: AgentToolCategory.Read, FilePath: { } path })
            {
                yield return path;
            }
        }
    }

    public static int ReadCount(CostSessionInput input)
    {
        var count = 0;
        for (var index = 0; index < input.Activity.Count; index++)
        {
            if (input.Activity[index] is { Kind: CostActivityKind.ToolStarted, ToolCategory: AgentToolCategory.Read or AgentToolCategory.Search })
            {
                count++;
            }
        }

        return count;
    }

    public static int EditCount(CostSessionInput input)
    {
        var count = 0;
        for (var index = 0; index < input.Activity.Count; index++)
        {
            if (input.Activity[index].Kind == CostActivityKind.FileChanged)
            {
                count++;
            }
        }

        return count;
    }
}
