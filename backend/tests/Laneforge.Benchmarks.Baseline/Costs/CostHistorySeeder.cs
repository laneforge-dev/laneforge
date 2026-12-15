using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Benchmarks.Baseline.Costs;

internal static class CostHistorySeeder
{
    private static readonly DateTimeOffset Created = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static void Seed(OldHost host, DateTimeOffset now, bool withTools)
    {
        var repository = host.AddRepository("/repo");
        var lane = new StoredLane(Guid.NewGuid(), repository.Id, "lane", "lane", "/worktrees/lane", Created);
        host.Commit(database => database.Lanes.Add(lane));
        foreach (var session in CostHistoryRow.ReadAll().GroupBy(row => row.Session))
        {
            var sessionId = Guid.NewGuid();
            host.Commit(database =>
            {
                database.AgentSessions.Add(new AgentSession(
                    sessionId,
                    AgentSessionKind.Managed,
                    AgentVendor.ClaudeCode,
                    repository.Id,
                    lane.Id,
                    $"ext-{session.Key}",
                    "/worktrees/lane",
                    null,
                    AgentSessionStatus.Idle,
                    null,
                    null,
                    Created,
                    Created));
                var tool = 0;
                foreach (var row in session)
                {
                    var at = now.AddMinutes(-row.MinutesAgo);
                    database.AgentEvents.Add(
                        sessionId,
                        new AgentEvent(
                            AgentEventKind.Usage,
                            CostUsd: row.CostUsd,
                            Usage: new AgentUsage(row.Model, row.Input, row.CacheRead, 0, row.Output),
                            CostSource: CostSource.Reported),
                        at);
                    if (withTools && row.Tool)
                    {
                        var id = $"t{tool++}";
                        database.AgentEvents.Add(sessionId, new AgentEvent(AgentEventKind.ToolUse, ToolName: "Bash", ToolUseId: id, ToolInput: "{\"command\":\"dotnet test\"}"), at);
                        database.AgentEvents.Add(sessionId, new AgentEvent(AgentEventKind.ToolResult, Text: new string('x', 2000), ToolUseId: id, IsError: row.ToolError), at);
                    }
                }
            });
        }
    }
}
