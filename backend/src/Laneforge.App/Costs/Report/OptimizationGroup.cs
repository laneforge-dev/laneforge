namespace Laneforge.App.Costs.Report;

internal sealed class OptimizationGroup
{
    public List<long> Standard { get; } = [];
    public List<long> Concise { get; } = [];
    public List<long> Optimized { get; } = [];
}
