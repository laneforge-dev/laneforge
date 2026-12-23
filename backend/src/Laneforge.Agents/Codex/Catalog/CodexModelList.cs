namespace Laneforge.Agents.Codex.Catalog;

internal sealed record CodexModelList(
    AgentModelCatalog Catalog,
    string? DefaultModelId,
    IReadOnlyDictionary<string, IReadOnlyList<string>> CodexEfforts,
    IReadOnlyDictionary<string, string> DefaultEfforts)
{
    public const string ExtraHigh = "xhigh";

    public static CodexModelList Empty { get; } = new(AgentModelCatalog.Unavailable, null, new Dictionary<string, IReadOnlyList<string>>(), new Dictionary<string, string>());

    public CodexTurnModel ForTurn(string? model, string? effort, bool overridden)
    {
        var turnModel = model is { Length: > 0 } ? model : overridden ? DefaultModelId : null;
        if (effort is { Length: > 0 })
        {
            return new CodexTurnModel(turnModel, ToCodexEffort(model, effort));
        }

        var key = turnModel ?? DefaultModelId;
        return new CodexTurnModel(turnModel, overridden && key is not null && DefaultEfforts.TryGetValue(key, out var fallback) ? fallback : null);
    }

    public string ToCodexEffort(string? model, string effort)
    {
        if (effort != AgentEfforts.Max)
        {
            return effort;
        }

        var key = model is { Length: > 0 } ? model : DefaultModelId;
        if (key is not null && CodexEfforts.TryGetValue(key, out var supported))
        {
            return supported.Contains(AgentEfforts.Max) ? AgentEfforts.Max : ExtraHigh;
        }

        return ExtraHigh;
    }
}
