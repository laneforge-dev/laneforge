namespace Laneforge.Agents.Claude.Catalog;

internal static class ClaudeModelCatalog
{
    private const string FullIdPrefix = "claude-";

    public static IReadOnlyList<AgentModel> Models { get; } =
    [
        new("fable", "Fable 5.2", [AgentEfforts.Low, AgentEfforts.Medium, AgentEfforts.High, AgentEfforts.Max]),
        new("opus", "Opus 5.5", [AgentEfforts.Low, AgentEfforts.Medium, AgentEfforts.High, AgentEfforts.Max]),
        new("sonnet", "Sonnet 5.5", [AgentEfforts.Low, AgentEfforts.Medium, AgentEfforts.High]),
        new("haiku", "Haiku 5.5", [])
    ];

    public static AgentModelCatalog Catalog { get; } = new(AgentEfforts.All, Models);

    public static bool IsSubstitute(string chosen, string answered)
    {
        if (chosen.StartsWith(FullIdPrefix, StringComparison.Ordinal))
        {
            return answered.StartsWith(FullIdPrefix, StringComparison.Ordinal)
                && !answered.StartsWith(chosen, StringComparison.Ordinal)
                && !chosen.StartsWith(answered, StringComparison.Ordinal);
        }

        var known = false;
        var other = false;
        foreach (var model in Models)
        {
            if (model.Id == chosen)
            {
                known = true;
            }
            else if (answered.Contains(model.Id, StringComparison.Ordinal))
            {
                other = true;
            }
        }

        return known && other;
    }
}
