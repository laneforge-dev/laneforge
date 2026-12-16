using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Requests;
using System.Text;

namespace Laneforge.Agents.Codex.Sessions;

internal static class CodexApprovals
{
    public const string Accept = "accept";
    public const string AcceptForSession = "acceptForSession";
    public const string Decline = "decline";
    public const string Denied = "denied";

    public static PendingInputRequest? TryOpen(CodexRequestId id, CodexMethod method, ReadOnlySpan<byte> parameters, CodexSessionState state)
    {
        var request = method switch
        {
            CodexMethod.CommandExecutionRequestApproval => Command(id.Raw, parameters),
            CodexMethod.FileChangeRequestApproval => FileChange(id.Raw, parameters),
            _ => null
        };
        if (request is not null)
        {
            var kind = method == CodexMethod.CommandExecutionRequestApproval ? CodexApprovalKind.Command : CodexApprovalKind.FileChange;
            state.Approvals.Open(id.Raw, new CodexPendingApproval(id, kind));
        }

        return request;
    }

    public static bool IsUnsupported(CodexMethod method) =>
        method is CodexMethod.PermissionsRequestApproval or CodexMethod.ApplyPatchApproval or CodexMethod.ExecCommandApproval;

    public static CodexReply UnsupportedDecision(CodexMethod method) =>
        new CodexReplyDecision(method == CodexMethod.PermissionsRequestApproval ? Decline : Denied);

    public static CodexReply Decision(CodexPendingApproval pending, PendingInputAnswer answer) => new CodexReplyDecision(answer.Decision switch
    {
        PendingInputDecision.Allow => Accept,
        PendingInputDecision.AllowForSession => AcceptForSession,
        _ => Decline
    });

    public static PendingInputRequest Command(string requestId, ReadOnlySpan<byte> parameters)
    {
        var request = JsonLine.TryRead(parameters, CodexJsonContext.Default.CodexCommandApprovalRequest, out var parsed) ? parsed : new CodexCommandApprovalRequest();
        return new PendingInputRequest(
            requestId, PendingInputKind.Approval, PendingInputAction.RunCommand, request.Command, request.Reason, request.Cwd,
            "Bash", request.ItemId, Raw(parameters), CanAllowForSession: true, IsSubagent: false, Questions: []);
    }

    public static PendingInputRequest FileChange(string requestId, ReadOnlySpan<byte> parameters)
    {
        var request = JsonLine.TryRead(parameters, CodexJsonContext.Default.CodexFileChangeApprovalRequest, out var parsed) ? parsed : new CodexFileChangeApprovalRequest();
        return new PendingInputRequest(
            requestId, PendingInputKind.Approval, PendingInputAction.ApplyFileChanges, request.GrantRoot, request.Reason, null,
            "FileChange", request.ItemId, Raw(parameters), CanAllowForSession: true, IsSubagent: false, Questions: []);
    }

    private static string? Raw(ReadOnlySpan<byte> parameters) =>
        JsonLine.LooksLikeObject(parameters) ? Encoding.UTF8.GetString(parameters) : null;
}
