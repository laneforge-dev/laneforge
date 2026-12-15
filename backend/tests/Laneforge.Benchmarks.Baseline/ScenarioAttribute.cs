namespace Laneforge.Benchmarks.Baseline;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ScenarioAttribute(string code) : Attribute
{
    public string Code { get; } = code;
}
