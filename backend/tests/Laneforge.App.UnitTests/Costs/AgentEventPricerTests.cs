using Laneforge.Agents.Models.Events;
using Laneforge.App.Costs.Pricing;
using static Laneforge.Testing.Builders.CostBuilders;

namespace Laneforge.App.UnitTests.Costs;

public sealed class AgentEventPricerTests
{
    private readonly AgentEventPricer _pricer = new(new ModelPricing());

    [Fact]
    public void Reported_cost_is_kept()
    {
        var usage = new UsageReported(AUsage("claude-sonnet-4-6"), new AgentCost(0.5, 1, AgentCostSource.Reported));

        var priced = _pricer.Price(usage);

        priced.Cost.Should().Be(usage.Cost);
        priced.Usage.ContextWindow.Should().Be(1_000_000);
    }

    [Fact]
    public void Missing_cost_is_estimated_for_a_known_model()
    {
        var priced = _pricer.Price(new UsageReported(AUsage("claude-sonnet-4-6", 1_000_000, output: 0), new AgentCost(null, null, AgentCostSource.Reported)));

        priced.Cost.TurnUsd.Should().BeApproximately(3, 1e-9);
        priced.Cost.Source.Should().Be(AgentCostSource.Estimated);
    }

    [Fact]
    public void Unknown_model_stays_unpriced()
    {
        var usage = new UsageReported(AUsage("my-local-model"), new AgentCost(null, null, AgentCostSource.Reported));

        _pricer.Price(usage).Should().Be(usage);
    }

    [Fact]
    public void Known_context_window_is_not_replaced()
    {
        var priced = _pricer.Price(new UsageReported(AUsage("claude-sonnet-4-6", window: 200_000), new AgentCost(0.1, null, AgentCostSource.Reported)));

        priced.Usage.ContextWindow.Should().Be(200_000);
    }
}
