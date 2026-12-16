using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Persistence;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostSessionInput(
    CostSessionRow Session,
    IReadOnlyList<CostUsage> Usages,
    IReadOnlyList<CostActivity> Activity,
    string? MainModel,
    double CostUsd,
    double EstimatedUsd)
{
    public IEnumerable<AgentUsage> TokenUsages()
    {
        for (var index = 0; index < Usages.Count; index++)
        {
            yield return Usages[index].Usage;
        }
    }

    public IEnumerable<string> ReadFilePaths()
    {
        for (var index = 0; index < Activity.Count; index++)
        {
            if (Activity[index] is { Kind: CostActivityKind.ToolStarted, ToolCategory: AgentToolCategory.Read, FilePath: { } path })
            {
                yield return path;
            }
        }
    }

    public int ReadCount()
    {
        var count = 0;
        for (var index = 0; index < Activity.Count; index++)
        {
            if (Activity[index] is { Kind: CostActivityKind.ToolStarted, ToolCategory: AgentToolCategory.Read or AgentToolCategory.Search })
            {
                count++;
            }
        }

        return count;
    }

    public int EditCount()
    {
        var count = 0;
        for (var index = 0; index < Activity.Count; index++)
        {
            if (Activity[index].Kind == CostActivityKind.FileChanged)
            {
                count++;
            }
        }

        return count;
    }
}
