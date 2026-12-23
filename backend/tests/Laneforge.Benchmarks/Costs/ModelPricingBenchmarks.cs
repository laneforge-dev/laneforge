using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Pricing;
using Laneforge.Testing.Builders;

namespace Laneforge.Benchmarks.Costs;

[Scenario("Model pricing", "ModelPricing.Estimate (per-model-string memo)", 88, "69/88-k-costs-budgets", "one usage estimate for each of the 10 model strings in `costs/models.txt` (dated, dotted, bracketed, Bedrock, Vertex, Codex and unknown names)")]
public class ModelPricingBenchmarks : BenchmarkBase
{
    private readonly ModelPricing _pricing = new();
    private AgentUsage[] _usages = [];

    [GlobalSetup]
    public void Setup()
    {
        _usages = [.. BenchmarkFixtures.Text("costs/models.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(model => CostBuilders.AUsage(model, 250_000, 30_000, 5_000, 4_000))];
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
