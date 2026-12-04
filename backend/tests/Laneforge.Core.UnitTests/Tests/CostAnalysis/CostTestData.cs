using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.UnitTests.Tests.CostAnalysis;

internal static class CostTestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    public static AgentSession Session(
        Guid? repositoryId = null,
        Guid? laneId = null,
        string cwd = "/repo",
        AgentSessionStatus status = AgentSessionStatus.Stopped) =>
        new(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            AgentVendor.ClaudeCode,
            repositoryId,
            laneId,
            "external",
            cwd,
            null,
            status,
            "Agent",
            null,
            Now.AddDays(-1),
            Now);

    public static CostRecord Record(
        AgentSession session,
        double? cost,
        AgentUsage? usage = null,
        DateTimeOffset? at = null,
        bool estimated = false) =>
        new(session.Id, at ?? Now, usage, cost, estimated);

    public static AgentUsage Usage(
        string model = "claude-sonnet-5-5",
        long input = 1000,
        long cached = 0,
        long write = 0,
        long output = 100,
        long? context = null,
        long? window = null) =>
        new(model, input, cached, write, output, ContextTokens: context, ContextWindow: window);

    public static AgentEvent Read(string path, string id) =>
        new(AgentEventKind.ToolUse, ToolName: "Read", ToolUseId: id, ToolInput: "{\"file_path\":\"" + path + "\"}");
}
