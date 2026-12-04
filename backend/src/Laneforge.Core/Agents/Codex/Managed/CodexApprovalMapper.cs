using System.Text.Json;
using Laneforge.Core.Agents.Codex.Protocol.Requests;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexApprovalMapper
{
    private const string CommandMethod = "item/commandExecution/requestApproval";
    private const string FileChangeMethod = "item/fileChange/requestApproval";

    public static PendingInputRequest? TryMap(string requestId, string method, JsonElement parameters) => method switch
    {
        CommandMethod => Command(requestId, parameters),
        FileChangeMethod => FileChange(requestId, parameters),
        _ => null
    };

    private static PendingInputRequest Command(string requestId, JsonElement parameters)
    {
        var request = JsonLine.TryRead(parameters, CodexJsonContext.Default.CodexCommandApprovalRequest)
                      ?? new CodexCommandApprovalRequest();
        return new PendingInputRequest(
            requestId,
            PendingInputKind.Approval,
            "Run a command",
            request.Command,
            CommandReason(request.Cwd, request.Reason),
            "Bash",
            request.ItemId,
            Raw(parameters),
            CanAllowForSession: true);
    }

    private static PendingInputRequest FileChange(string requestId, JsonElement parameters)
    {
        var request = JsonLine.TryRead(parameters, CodexJsonContext.Default.CodexFileChangeApprovalRequest)
                      ?? new CodexFileChangeApprovalRequest();
        return new PendingInputRequest(
            requestId,
            PendingInputKind.Approval,
            "Apply file changes",
            request.GrantRoot,
            request.Reason,
            "FileChange",
            request.ItemId,
            Raw(parameters),
            CanAllowForSession: true);
    }

    private static string? CommandReason(string? cwd, string? reason)
    {
        if (cwd is not { Length: > 0 })
        {
            return reason;
        }

        return reason is { Length: > 0 } ? $"Folder: {cwd}\nReason: {reason}" : $"Folder: {cwd}";
    }

    private static string? Raw(JsonElement parameters) =>
        parameters.ValueKind == JsonValueKind.Object ? parameters.GetRawText() : null;
}
