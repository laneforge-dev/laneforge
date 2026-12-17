using Laneforge.App.Costs.Pricing;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class ModelPricingTests
{
    private readonly ModelPricing _pricing = new();

    [Theory]
    [InlineData("claude-sonnet-4-5-20250929", "claude-sonnet-4-5")]
    [InlineData("claude-opus-4.6", "claude-opus-4-6")]
    [InlineData("claude-opus-5-5[1m]", "claude-opus-5-5")]
    [InlineData("us.anthropic.claude-haiku-4-5-v1:0", "claude-haiku-4-5")]
    [InlineData("anthropic/claude-sonnet-5-5", "claude-sonnet-5-5")]
    [InlineData("claude-opus-4-5@20251101", "claude-opus-4-5")]
    [InlineData("GPT-5.1-Codex", "gpt-5.1-codex")]
    public void Normalize_strips_dates_prefixes_and_suffixes(string model, string expected) =>
        _pricing.Normalize(model).Should().Be(expected);

    [Fact]
    public void Credits_use_standard_codex_rates_without_long_context_surcharge()
    {
        var usage = AUsage("GPT-6.2-ASTRA-2026-11-25", 250_000, 300_000, 0, 100_000, reasoning: 50_000);

        _pricing.EstimateCredits(usage).Should().BeApproximately(153, 1e-9);
        _pricing.Estimate(usage).Should().BeApproximately(10.24, 1e-9);
        _pricing.EstimateCredits(usage with { Model = "claude-sonnet-4-6" }).Should().BeNull();
    }

    [Fact]
    public void Unknown_or_empty_models_have_no_policy()
    {
        _pricing.ContextWindow("claude-opus-9-9").Should().BeNull();
        _pricing.ContextWindow(null).Should().BeNull();
        _pricing.Normalize("  ").Should().BeNull();
        _pricing.Estimate(AUsage("my-local-model", 1000, 0, 0, 1000)).Should().BeNull();
    }

    [Fact]
    public void Claude_models_price_input_cache_and_output()
    {
        var usage = AUsage("claude-sonnet-4-6", 1_000_000, 2_000_000, 1_000_000, 100_000, writeLong: 500_000);

        var expected = 3 + 2 * 0.3 + 0.5 * 3.75 + 0.5 * 3.75 * 1.6 + 0.1 * 15;
        _pricing.Estimate(usage).Should().BeApproximately(expected, 1e-9);
    }

    [Fact]
    public void Long_prompts_use_long_context_rates()
    {
        _pricing.Estimate(AUsage("claude-sonnet-4-5", 100_000, 0, 0, 0)).Should().BeApproximately(0.3, 1e-9);
        _pricing.Estimate(AUsage("claude-sonnet-4-5", 300_000, 0, 0, 0)).Should().BeApproximately(1.8, 1e-9);
    }

    [Fact]
    public void Codex_cached_input_uses_the_read_rate()
    {
        var usage = AUsage("gpt-5-codex", 200_000, 800_000, 0, 50_000, reasoning: 20_000);

        _pricing.Estimate(usage).Should().BeApproximately(0.2 * 1.25 + 0.8 * 0.125 + 0.05 * 10, 1e-9);
        _pricing.PricesAsOf.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Policy_exposes_behaviour_without_raw_rates()
    {
        var usage = AUsage("claude-sonnet-4-6", 300_000, 0, 0, 10_000);

        _pricing.ContextWindow(usage.Model).Should().Be(1_000_000);
        ModelCost.PromptTokens(usage).Should().Be(300_000);
        _pricing.EstimateStandardInput(usage.Model, 1_000_000).Should().Be(3);
        _pricing.EstimateCacheReadSavings(usage.Model, 1_000_000).Should().BeApproximately(2.7, 1e-9);
        _pricing.EstimateAs("claude-sonnet-5-5", usage).Should().NotBeNull();
    }

    [Fact]
    public void Long_context_premium_uses_a_strict_threshold()
    {
        var boundary = AUsage("claude-sonnet-4-5", 200_000, 0, 0, 0);
        var above = boundary with { InputTokens = 300_000 };

        _pricing.LongContextPremium(boundary).Should().BeNull();
        var premium = _pricing.LongContextPremium(above);
        premium.Should().NotBeNull();
        premium!.Value.Threshold.Should().Be(200_000);
        premium.Value.PremiumUsd.Should().BeApproximately(0.9, 1e-9);
        _pricing.LongContextPremium(above with { Model = "unknown" }).Should().BeNull();
    }

    [Fact]
    public void Memo_returns_the_same_lookup()
    {
        var first = _pricing.Lookup("claude-sonnet-4-5-20250929");

        _pricing.Lookup("claude-sonnet-4-5-20250929").Should().Be(first);
        _pricing.MemoizedCount.Should().Be(1);
    }

    [Fact]
    public void Memo_respects_its_cap()
    {
        for (var index = 0; index < ModelPricing.MaximumMemoizedModels + 50; index++)
        {
            _pricing.Lookup($"model-{index}");
        }

        _pricing.MemoizedCount.Should().Be(ModelPricing.MaximumMemoizedModels);
        _pricing.Lookup("model-300").Name.Should().Be("model-300");
    }
}
