namespace Laneforge.Benchmarks;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class NewInIssueAttribute(int issue) : Attribute
{
    public int Issue { get; } = issue;
}
