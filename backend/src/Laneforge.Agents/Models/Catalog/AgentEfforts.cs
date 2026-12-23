namespace Laneforge.Agents.Models.Catalog;

public static class AgentEfforts
{
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";
    public const string Max = "max";

    public static IReadOnlyList<string> All { get; } = [Low, Medium, High, Max];

    public static bool IsKnown(string? value) => value is Low or Medium or High or Max;
}
