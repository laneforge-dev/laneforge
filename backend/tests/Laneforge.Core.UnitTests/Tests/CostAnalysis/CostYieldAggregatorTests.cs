using Laneforge.Core.CostAnalysis;
using Laneforge.Core.CostAnalysis.Models;
using static Laneforge.Core.UnitTests.Tests.CostAnalysis.CostTestData;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

public sealed class CostYieldAggregatorTests
{
    [Fact]
    public void Summarize_Should_TotalLaneOutcomes_And_MarkSessionMixed()
    {
        var repository = Guid.NewGuid();
        var productiveLane = new StoredLane(Guid.NewGuid(), repository, "shipped", "lf/shipped", "/repo/shipped", Now);
        var revertedLane = new StoredLane(Guid.NewGuid(), repository, "reverted", "lf/reverted", "/repo/reverted", Now);
        var lookup = new CostLaneLookup([productiveLane, revertedLane]);
        var session = Session(repository);
        CostSessionInput[] inputs =
        [
            new(session,
            [
                Record(session, 4) with { Branch = productiveLane.Branch, RepositoryId = repository },
                Record(session, 1.5) with { Branch = revertedLane.Branch, RepositoryId = repository }
            ], [])
        ];
        Dictionary<string, CostYieldKind> yields = new(StringComparer.Ordinal)
        {
            [productiveLane.Id.ToString()] = CostYieldKind.Productive,
            [revertedLane.Id.ToString()] = CostYieldKind.Reverted
        };

        var summary = CostYieldAggregator.Summarize(inputs, lookup, yields);

        summary.Totals[CostYieldKind.Productive].Should().Be(4);
        summary.Totals[CostYieldKind.Reverted].Should().Be(1.5);
        summary.Sessions[session.Id].Should().Be(CostYieldKind.Mixed);
    }
}
