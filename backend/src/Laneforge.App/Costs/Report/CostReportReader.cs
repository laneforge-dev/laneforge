using System.Globalization;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Yield;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Costs.Report;

[ScopedService]
internal sealed class CostReportReader(IStoreSqlReader sql, IModelPricing pricing)
{
    public async Task<CostReportData> ReadAsync(CostReportRange range, Guid? repositoryId, AgentId? agent, CancellationToken cancellationToken)
    {
        var current = Parameters(range.From, range.To, range.UtcOffset, repositoryId, agent);
        var previous = Parameters(range.PreviousFrom, range.From, range.UtcOffset, repositoryId, agent);
        var totals = await sql.QueryAsync(CostReportSql.Totals, current, CostTotalsRow.Read, cancellationToken);
        var previousTotals = await sql.QueryAsync(CostReportSql.Totals, previous, CostTotalsRow.Read, cancellationToken);
        var unpriced = await sql.QueryAsync(CostReportSql.UnpricedModels, current, CostUnpricedModelRow.Read, cancellationToken);
        var days = await sql.QueryAsync(CostReportSql.ByDay, current, CostBucketRow.Read, cancellationToken);
        IReadOnlyList<CostBucketRow> hours = range.Hourly
            ? await sql.QueryAsync(CostReportSql.ByHour, current, CostBucketRow.Read, cancellationToken)
            : [];
        var repositories = await sql.QueryAsync(CostReportSql.ByRepository, current, CostBucketRow.ReadRepository, cancellationToken);
        var lanes = await sql.QueryAsync(CostReportSql.ByLane, current, CostBucketRow.Read, cancellationToken);
        var modelRows = await sql.QueryAsync(CostReportSql.ByModel, current, CostModelRow.Read, cancellationToken);
        var sessions = await sql.QueryAsync(CostReportSql.BySession, current, CostSessionRow.Read, cancellationToken);
        var laneRows = await sql.QueryAsync(CostReportSql.Lanes, current, CostLaneRow.Read, cancellationToken);

        var models = new List<CostBucketRow>(modelRows.Count);
        double? credits = null;
        foreach (var row in modelRows)
        {
            var modelCredits = pricing.EstimateCredits(new AgentUsage(row.Model, row.InputTokens, row.CachedInputTokens, 0, row.OutputTokens, 0, 0, null, null, null, null, null));
            if (modelCredits is { } value)
            {
                credits = (credits ?? 0) + value;
            }

            models.Add(new CostBucketRow
            {
                Key = row.Model,
                Label = row.Model == CostReportLabels.UnknownModel ? null : row.Model,
                CostUsd = row.CostUsd,
                EstimatedUsd = row.EstimatedUsd,
                Tokens = row.Tokens,
                Sessions = row.Sessions,
                CodexCredits = modelCredits
            });
        }

        var costLanes = new List<CostLane>(laneRows.Count);
        foreach (var row in laneRows)
        {
            costLanes.Add(new CostLane(row.LaneId, row.RepositoryId, row.RepositoryPath, row.BaseBranch, row.Kind, row.Branch, row.ForkCommit, row.LastHeadCommit, row.MergedAt, row.Status == LaneStatus.Deleted));
        }

        return new CostReportData(
            totals.Count > 0 ? totals[0] : CostTotalsRow.Empty,
            previousTotals.Count > 0 ? previousTotals[0] : CostTotalsRow.Empty,
            unpriced,
            days,
            hours,
            repositories,
            lanes,
            models,
            sessions,
            costLanes,
            credits);
    }

    public static string OffsetModifier(TimeSpan utcOffset) =>
        string.Create(CultureInfo.InvariantCulture, $"{(utcOffset < TimeSpan.Zero ? "-" : "+")}{Math.Abs((int)utcOffset.TotalMinutes)} minutes");

    private static StoreParameter[] Parameters(DateTimeOffset from, DateTimeOffset to, TimeSpan utcOffset, Guid? repositoryId, AgentId? agent) =>
    [
        new("@from", from),
        new("@to", to),
        new("@offset", OffsetModifier(utcOffset)),
        new("@repository_id", repositoryId),
        new("@agent_id", agent?.Value)
    ];
}
