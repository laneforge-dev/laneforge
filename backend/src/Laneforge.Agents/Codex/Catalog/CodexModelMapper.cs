using Laneforge.Agents.Codex.Protocol.Responses;

namespace Laneforge.Agents.Codex.Catalog;

internal static class CodexModelMapper
{
    public static CodexModelList Map(IReadOnlyList<CodexModelEntry> entries)
    {
        var models = new List<AgentModel>(entries.Count);
        var efforts = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var defaultEfforts = new Dictionary<string, string>(StringComparer.Ordinal);
        string? defaultId = null;
        IReadOnlyList<string> defaultLevels = [];
        foreach (var entry in entries)
        {
            var id = entry.Model is { Length: > 0 } model ? model : entry.Id;
            if (entry.Hidden || id is not { Length: > 0 } || efforts.ContainsKey(id))
            {
                continue;
            }

            var supported = Supported(entry);
            var levels = Levels(supported);
            var name = entry.DisplayName is { Length: > 0 } displayName ? displayName : id;
            efforts[id] = supported;
            if (entry.DefaultReasoningEffort is { Length: > 0 } defaultEffort)
            {
                defaultEfforts[id] = defaultEffort;
            }

            models.Add(new AgentModel(id, name, levels));
            if (entry.IsDefault && defaultId is null)
            {
                defaultId = id;
                defaultLevels = levels;
            }
        }

        return new CodexModelList(new AgentModelCatalog(defaultLevels, models), defaultId, efforts, defaultEfforts);
    }

    private static List<string> Supported(CodexModelEntry entry)
    {
        var supported = new List<string>();
        foreach (var option in entry.SupportedReasoningEfforts ?? [])
        {
            if (option.ReasoningEffort is { Length: > 0 } effort)
            {
                supported.Add(effort);
            }
        }

        return supported;
    }

    private static List<string> Levels(List<string> supported)
    {
        var levels = new List<string>(4);
        foreach (var level in AgentEfforts.All)
        {
            if (supported.Contains(level) || (level == AgentEfforts.Max && supported.Contains(CodexModelList.ExtraHigh)))
            {
                levels.Add(level);
            }
        }

        return levels;
    }
}
