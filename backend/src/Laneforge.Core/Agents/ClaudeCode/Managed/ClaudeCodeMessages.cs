using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Requests;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal static class ClaudeCodeMessages
{
    public static string UserMessage(string prompt) =>
        JsonSerializer.Serialize(
            new ClaudeUserInput(new ClaudeUserInputMessage(prompt)),
            ClaudeCodeJsonContext.Default.ClaudeUserInput);

    public static string UserMessage(string prompt, IReadOnlyList<ClaudeInputBlock> attachments) =>
        attachments.Count == 0
            ? UserMessage(prompt)
            : JsonSerializer.Serialize(
                new ClaudeUserBlocksInput(new ClaudeUserBlocksMessage(
                [
                    .. string.IsNullOrEmpty(prompt) ? Array.Empty<ClaudeInputBlock>() : [new ClaudeInputTextBlock(prompt)],
                    .. attachments
                ])),
                ClaudeCodeJsonContext.Default.ClaudeUserBlocksInput);

    public static string InterruptRequest(string requestId) =>
        JsonSerializer.Serialize(
            new ClaudeControlRequest(requestId, new ClaudeControlRequestBody("interrupt")),
            ClaudeCodeJsonContext.Default.ClaudeControlRequest);

    public static string PermissionResponse(string requestId, ClaudePermissionResult result) =>
        JsonSerializer.Serialize(
            new ClaudeControlResponse(new ClaudeControlResponseBody(requestId, result)),
            ClaudeCodeJsonContext.Default.ClaudeControlResponse);
}
