using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Pricing;
using Laneforge.Testing.Builders;

namespace Laneforge.Benchmarks.Costs;

public class ModelPricingBenchmarks : BenchmarkBase
{
    private static readonly string[] Models =
    [
        "claude-sonnet-4-5-20250929",
        "claude-opus-4.6",
        "claude-opus-5-5[1m]",
        "us.anthropic.claude-haiku-4-5-v1:0",
        "anthropic/claude-sonnet-5-5",
        "claude-opus-4-5@20251101",
        "GPT-5.1-Codex",
        "gpt-5-codex",
        "claude-sonnet-4-6",
        "my-local-model"
    ];

    private readonly ModelPricing _pricing = new();
    private AgentUsage[] _usages = [];

    [GlobalSetup]
    public void Setup()
    {
        _usages = [.. Models.Select(model => CostBuilders.AUsage(model, 250_000, 30_000, 5_000, 4_000))];
        foreach (var usage in _usages)
        {
            _pricing.Estimate(usage);
        }
    }

    [Benchmark(Baseline = true)]
    public double NormalizePerCall()
    {
        var total = 0.0;
        foreach (var usage in _usages)
        {
            total += _pricing.EstimateAs(ModelNames.Normalize(usage.Model), usage) ?? 0;
        }

        return total;
    }

    [Benchmark]
    public double Memoized()
    {
        var total = 0.0;
        foreach (var usage in _usages)
        {
            total += _pricing.Estimate(usage) ?? 0;
        }

        return total;
    }
}
