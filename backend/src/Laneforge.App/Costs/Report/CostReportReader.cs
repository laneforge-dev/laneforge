using System.Globalization;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.Persistence;
using Laneforge.App.Costs.Yield;
using Laneforge.App.Persistence;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Costs.Report;

[ScopedService]
internal sealed class CostReportReader(IStoreSqlReader sql, IModelPricing pricing)
{
    private const string DayBucket = "%Y-%m-%d";
    private const string HourBucket = "%Y-%m-%dT%H";

    public async Task<CostReportData> ReadAsync(CostReportRange range, Guid? repositoryId, AgentId? agent, CancellationToken cancellationToken)
    {
        var current = Parameters(range.From, range.To, range.UtcOffset, repositoryId, agent);
        var previous = Parameters(range.PreviousFrom, range.From, range.UtcOffset, repositoryId, agent);
        var groups = await sql.QueryAsync(CostReportSql.Groups, [.. current, new StoreParameter("@bucket", range.Hourly ? HourBucket : DayBucket)], CostGroupRow.Read, cancellationToken);
        var previousTotals = await sql.QueryAsync(CostReportSql.Totals, previous, CostTotalsRow.Read, cancellationToken);
        var repositoryRows = await sql.QueryAsync(CostReportSql.Repositories, [], CostRepositoryRow.Read, cancellationToken);
        var sessionRows = await sql.QueryAsync(CostReportSql.Sessions, [Ids(CostReportGroups.Distinct(groups, static group => group.SessionId))], CostSessionRow.Read, cancellationToken);
        var laneRows = await sql.QueryAsync(CostReportSql.Lanes, [Ids(CostReportGroups.Distinct(groups, static group => group.LaneId))], CostLaneRow.Read, cancellationToken);

        var repositoriesById = new Dictionary<string, CostRepositoryRow>(repositoryRows.Count, StringComparer.Ordinal);
        foreach (var row in repositoryRows)
        {
            repositoriesById[row.Id] = row;
        }

        var sessionsById = new Dictionary<string, CostSessionRow>(sessionRows.Count, StringComparer.Ordinal);
        foreach (var row in sessionRows)
        {
            sessionsById[SqliteValues.FromGuid(row.SessionId)] = row;
        }

        var laneNames = new Dictionary<string, string>(laneRows.Count, StringComparer.Ordinal);
        foreach (var row in laneRows)
        {
            laneNames[SqliteValues.FromGuid(row.LaneId)] = row.Name;
        }

        var modelRows = CostReportGroups.Models(groups);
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
            CostReportGroups.Totals(groups),
            previousTotals.Count > 0 ? previousTotals[0] : CostTotalsRow.Empty,
            CostReportGroups.UnpricedModels(groups),
            CostReportGroups.Days(groups),
            range.Hourly ? CostReportGroups.Hours(groups) : [],
            CostReportGroups.Repositories(groups, repositoriesById),
            CostReportGroups.Lanes(groups, laneNames),
            models,
            CostReportGroups.Sessions(groups, sessionsById),
            costLanes,
            credits);
    }

    public static string OffsetModifier(TimeSpan utcOffset) =>
        string.Create(CultureInfo.InvariantCulture, $"{(utcOffset < TimeSpan.Zero ? "-" : "+")}{Math.Abs((int)utcOffset.TotalMinutes)} minutes");

    private static StoreParameter Ids(string[] ids) => new("@ids", $"[\"{string.Join("\",\"", ids)}\"]");

    private static StoreParameter[] Parameters(DateTimeOffset from, DateTimeOffset to, TimeSpan utcOffset, Guid? repositoryId, AgentId? agent) =>
    [
        new("@from", from),
        new("@to", to),
        new("@offset", OffsetModifier(utcOffset)),
        new("@repository_id", repositoryId),
        new("@agent_id", agent?.Value)
    ];
}
