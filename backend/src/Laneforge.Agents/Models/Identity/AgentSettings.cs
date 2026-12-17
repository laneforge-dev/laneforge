namespace Laneforge.Agents.Models.Identity;

public sealed record AgentSettings(string? ExecutablePath)
{
    public string? HomePath { get; init; }
    public static AgentSettings Default { get; } = new((string?)null);
}
