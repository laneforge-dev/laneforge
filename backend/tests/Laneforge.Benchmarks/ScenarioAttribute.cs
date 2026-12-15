namespace Laneforge.Benchmarks;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ScenarioAttribute(string title, string code, int issue, string branch, string input) : Attribute
{
    public string Title { get; } = title;

    public string Code { get; } = code;

    public int Issue { get; } = issue;

    public string Branch { get; } = branch;

    public string Input { get; } = input;
}
