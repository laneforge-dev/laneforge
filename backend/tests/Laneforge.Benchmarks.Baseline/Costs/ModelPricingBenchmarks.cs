using BenchmarkDotNet.Attributes;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Pricing;

namespace Laneforge.Benchmarks.Baseline.Costs;

[Scenario("ModelPricing.Estimate (ModelNames.Normalize on every call)")]
public class ModelPricingBenchmarks : BenchmarkBase
{
    private readonly ModelPricing _pricing = new();
    private AgentUsage[] _usages = [];

    [GlobalSetup]
    public void Setup()
    {
        _usages = [.. BenchmarkFixtures.Text("costs/models.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(model => new AgentUsage(model, 250_000, 30_000, 5_000, 4_000))];
        foreach (var usage in _usages)
        {
            _pricing.Estimate(usage);
        }
    }

    [Benchmark]
    public double Estimate()
    {
        var total = 0.0;
        foreach (var usage in _usages)
        {
            total += _pricing.Estimate(usage) ?? 0;
        }

        return total;
    }
}
