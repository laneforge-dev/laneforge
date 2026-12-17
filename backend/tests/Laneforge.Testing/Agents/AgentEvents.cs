using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;

namespace Laneforge.Testing.Agents;

public static class AgentEvents
{
    public static TextReceived Text(string text) => new(text, []);

    public static ToolStarted ToolStarted(string name, AgentToolCategory category, string? filePath = null) =>
        new(new AgentToolCall(Guid.NewGuid().ToString("N"), name, category, null, filePath));

    public static ToolFinished ToolCompleted(string toolUseId, string? text = null) => new(toolUseId, text, false, null, []);

    public static UsageReported Usage(string model, long input, long output, double turnUsd) =>
        new(new AgentUsage(model, input, 0, 0, output, 0, 0, null, null, null, null, null), new AgentCost(turnUsd, null, AgentCostSource.Reported));

    public static InputRequested Approval(string requestId, string toolName) =>
        new(new PendingInputRequest(requestId, PendingInputKind.Approval, PendingInputAction.UseTool, null, null, null, toolName, null, null, true, false, []));

    public static StatusChanged Status(AgentStatus status, string? externalSessionId = null) => new(status, externalSessionId, null);
}
