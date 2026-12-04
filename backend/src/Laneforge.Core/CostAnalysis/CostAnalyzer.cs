using Laneforge.Core.Abstraction.CostAnalysis;
using Laneforge.Core.Abstraction.Pricing;
using Laneforge.Core.CostAnalysis.Insights;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis;

[SingletonService]
internal sealed class CostAnalyzer(IEnumerable<ICostInsightRule> rules, IModelPricing pricing)
{
    public const int MaximumPerKind = 3;
    public const int MaximumInsights = 10;

    public IReadOnlyList<CostInsight> FindInsights(
        IReadOnlyList<CostSessionInput> sessions,
        IReadOnlyList<CostLaneOverlap> overlaps,
        IReadOnlySet<CostInsightSetting> enabledSettings)
    {
        var context = new CostInsightContext(sessions, pricing, overlaps);
        var costs = sessions.ToDictionary(input => input.Session.Id, input => input.CostUsd);
        return
        [
            .. rules
                .SelectMany(rule => rule.Evaluate(context))
                .Where(insight => CostInsightSettings.For(insight.Kind) is not { } setting || !enabledSettings.Contains(setting))
                .GroupBy(insight => insight.Kind, StringComparer.Ordinal)
                .SelectMany(group => group
                    .OrderByDescending(insight => insight.SavingsUsd ?? 0)
                    .ThenByDescending(insight => insight.SessionId is { } id ? costs.GetValueOrDefault(id) : 0)
                    .Take(MaximumPerKind))
                .OrderByDescending(insight => insight.Severity)
                .ThenByDescending(insight => insight.SavingsUsd ?? 0)
                .ThenBy(insight => insight.Kind, StringComparer.Ordinal)
                .Take(MaximumInsights)
        ];
    }

    public static IReadOnlyList<CostSessionInput> BuildInputs(
        IReadOnlyList<AgentSession> sessions,
        IEnumerable<(Guid SessionId, AgentEvent Event, DateTimeOffset CreatedAt)> events,
        DateTimeOffset from,
        DateTimeOffset to)
    {
        var bySession = events
            .GroupBy(entry => entry.SessionId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        List<CostSessionInput> inputs = [];
        foreach (var session in sessions)
        {
            if (!bySession.TryGetValue(session.Id, out var entries))
            {
                continue;
            }

            List<CostRecord> records = [];
            List<AgentEvent> activity = [];
            var retrying = false;
            foreach (var (_, agentEvent, createdAt) in entries)
            {
                retrying = agentEvent.Kind switch
                {
                    AgentEventKind.ToolResult => agentEvent.IsError,
                    AgentEventKind.Retry => true,
                    AgentEventKind.Prompt => false,
                    _ => retrying
                };
                var occurredAt = agentEvent.Usage?.OccurredAt ?? createdAt;
                if (occurredAt < from || occurredAt >= to)
                {
                    continue;
                }

                if (agentEvent.Kind == AgentEventKind.Usage)
                {
                    if (ReadUsage(session.Id, agentEvent, createdAt, session.RepositoryId) is { } record)
                    {
                        records.Add(record with { Retry = retrying });
                    }
                }
                else
                {
                    activity.Add(agentEvent);
                }
            }

            if (records.Count > 0 || activity.Count > 0)
            {
                inputs.Add(new CostSessionInput(session, records, activity));
            }
        }

        return inputs;
    }

    public static CostRecord? ReadUsage(
        Guid sessionId,
        AgentEvent agentEvent,
        DateTimeOffset createdAt,
        Guid? repositoryId = null) =>
        agentEvent.Kind == AgentEventKind.Usage && (agentEvent.Usage is not null || agentEvent.CostUsd is not null)
            ? new CostRecord(
                sessionId,
                agentEvent.Usage?.OccurredAt ?? createdAt,
                agentEvent.Usage,
                agentEvent.CostUsd,
                agentEvent.CostSource == CostSource.Estimated,
                agentEvent.Usage?.Branch,
                repositoryId)
            : null;
}
