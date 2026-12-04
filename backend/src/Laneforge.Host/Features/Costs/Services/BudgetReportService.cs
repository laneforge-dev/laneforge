using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Core.CostAnalysis;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Core.CostAnalysis.Models;
using Laneforge.Host.Features.Costs.Extensions;

namespace Laneforge.Host.Features.Costs.Services;

[SingletonService]
internal sealed class BudgetReportService(CostEventReader events, BudgetSettingsService budgets, TimeProvider timeProvider)
{
    private static readonly string[] UsageKinds = [CostEventReader.UsageKind];

    public async Task<BudgetStatusContract[]> ReadAsync(TimeSpan utcOffset, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var settings = budgets.Current;
        if (BudgetCalculator.EarliestPeriodStart(settings, now, utcOffset) is not { } start)
        {
            return [];
        }

        var entries = await events.ReadAsync(UsageKinds, start, cancellationToken);
        return Evaluate(settings, entries, start, now, utcOffset);
    }

    public static BudgetStatusContract[] Evaluate(
        BudgetSettings settings,
        IEnumerable<(Guid SessionId, AgentEvent Event, DateTimeOffset CreatedAt)> entries,
        DateTimeOffset? start,
        DateTimeOffset now,
        TimeSpan utcOffset)
    {
        if (start is null)
        {
            return [];
        }

        var to = now.AddMinutes(1);
        var records = entries
            .Select(entry => CostAnalyzer.ReadUsage(entry.SessionId, entry.Event, entry.CreatedAt))
            .OfType<CostRecord>()
            .Where(record => record.OccurredAt >= start && record.OccurredAt < to)
            .ToArray();
        return [.. BudgetCalculator.Evaluate(settings, records, now, utcOffset).Select(status => status.ToContract())];
    }
}
