namespace Laneforge.App.Costs.Insights;

internal sealed class CostInsightNotApplicableException(string kind)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Insight cannot be applied", ErrorCodes.CostInsightNotApplicable, $"The insight '{kind}' has no setting to apply.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "kind", kind } };
}
