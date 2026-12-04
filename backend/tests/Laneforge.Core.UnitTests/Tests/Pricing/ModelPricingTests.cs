using Laneforge.Core.Pricing;

namespace Laneforge.Core.UnitTests.Tests.Pricing;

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
    public void Normalize_Should_StripDatesPrefixesAndSuffixes(string model, string expected) =>
        _pricing.Normalize(model).Should().Be(expected);

    [Fact]
    public void EstimateCredits_Should_UseStandardCodexRatesWithoutLongContextSurcharge()
    {
        var usage = new AgentUsage("GPT-6.2-ASTRA-2026-11-25", 250_000, 300_000, 0, 100_000, ReasoningTokens: 50_000);

        _pricing.EstimateCredits(usage).Should().BeApproximately(153, 1e-9);
        _pricing.Estimate(usage).Should().BeApproximately(10.24, 1e-9);
        _pricing.EstimateCredits(usage with { Model = "claude-sonnet-4-6" }).Should().BeNull();
    }

    [Fact]
    public void Policy_Should_ReturnNull_When_ModelIsUnknownOrEmpty()
    {
        _pricing.ContextWindow("claude-opus-9-9").Should().BeNull();
        _pricing.ContextWindow(null).Should().BeNull();
        _pricing.Normalize("  ").Should().BeNull();
        _pricing.Estimate(new AgentUsage("my-local-model", 1000, 0, 0, 1000)).Should().BeNull();
    }

    [Fact]
    public void Estimate_Should_PriceInputCacheAndOutput_When_ClaudeModelIsKnown()
    {
        var usage = new AgentUsage("claude-sonnet-4-6", 1_000_000, 2_000_000, 1_000_000, 100_000, CacheWriteLongTokens: 500_000);

        var cost = _pricing.Estimate(usage);

        var expected = 3 + 2 * 0.3 + 0.5 * 3.75 + 0.5 * 3.75 * 1.6 + 0.1 * 15;
        cost.Should().BeApproximately(expected, 1e-9);
    }

    [Fact]
    public void Estimate_Should_UseLongContextRates_When_PromptPassesThreshold()
    {
        var shortCall = _pricing.Estimate(new AgentUsage("claude-sonnet-4-5", 100_000, 0, 0, 0));
        var longCall = _pricing.Estimate(new AgentUsage("claude-sonnet-4-5", 300_000, 0, 0, 0));

        shortCall.Should().BeApproximately(0.3, 1e-9);
        longCall.Should().BeApproximately(1.8, 1e-9);
    }

    [Fact]
    public void Estimate_Should_BillCachedInputAtReadRate_When_CodexModelHasNoCacheWritePrice()
    {
        var usage = new AgentUsage("gpt-5-codex", 200_000, 800_000, 0, 50_000, ReasoningTokens: 20_000);

        var cost = _pricing.Estimate(usage);

        cost.Should().BeApproximately(0.2 * 1.25 + 0.8 * 0.125 + 0.05 * 10, 1e-9);
        _pricing.PricesAsOf.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Policy_Should_ExposeBehaviorWithoutExposingRawRates()
    {
        var usage = new AgentUsage("claude-sonnet-4-6", 300_000, 0, 0, 10_000);

        _pricing.ContextWindow(usage.Model).Should().Be(1_000_000);
        _pricing.PromptTokens(usage).Should().Be(300_000);
        _pricing.EstimateStandardInput(usage.Model, 1_000_000).Should().Be(3);
        _pricing.EstimateCacheReadSavings(usage.Model, 1_000_000).Should().Be(2.7);
        _pricing.EstimateAs("claude-sonnet-5-5", usage).Should().NotBeNull();
    }

    [Fact]
    public void LongContextPremium_Should_UseStrictThresholdAndReturnPremium()
    {
        var boundary = new AgentUsage("claude-sonnet-4-5", 200_000, 0, 0, 0);
        var above = boundary with { InputTokens = 300_000 };

        _pricing.LongContextPremium(boundary).Should().BeNull();
        _pricing.LongContextPremium(above).Should().Be((200_000L, 0.9));
        _pricing.LongContextPremium(above with { Model = "unknown" }).Should().BeNull();
    }
}
