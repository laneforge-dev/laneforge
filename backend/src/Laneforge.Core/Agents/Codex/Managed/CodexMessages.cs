using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Codex.Protocol.Requests;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Agents.Codex;

internal static class CodexMessages
{
    private static readonly ClientInfo Client = new("laneforge", "Laneforge", "0.1.0");

    private static CodexJsonContext Context => CodexJsonContext.Default;

    public static string Initialize(long id) =>
        Request(id, "initialize", new InitializeParams(Client), Context.JsonRpcRequestInitializeParams);

    public static string Initialized() =>
        JsonSerializer.Serialize(new JsonRpcNotification("initialized"), Context.JsonRpcNotification);

    public static string AccountRead(long id) =>
        Request(id, "account/read", new AccountReadParams(false), Context.JsonRpcRequestAccountReadParams);

    public static string ThreadStart(
        long id,
        string cwd,
        string mode,
        bool conciseResponses = false,
        bool compactCommandOutput = false) =>
        Request(
            id,
            "thread/start",
            ThreadParams(cwd, mode, null, conciseResponses, compactCommandOutput),
            Context.JsonRpcRequestThreadParams);

    public static string ThreadResume(
        long id,
        string cwd,
        string mode,
        string threadId,
        bool conciseResponses = false,
        bool compactCommandOutput = false) =>
        Request(
            id,
            "thread/resume",
            ThreadParams(cwd, mode, threadId, conciseResponses, compactCommandOutput),
            Context.JsonRpcRequestThreadParams);

    public static string ThreadFork(
        long id,
        string cwd,
        string mode,
        string threadId,
        bool conciseResponses = false,
        bool compactCommandOutput = false) =>
        Request(
            id,
            "thread/fork",
            ThreadParams(cwd, mode, threadId, conciseResponses, compactCommandOutput),
            Context.JsonRpcRequestThreadParams);

    public static string TurnStart(long id, string threadId, string prompt) =>
        Request(id, "turn/start", new TurnStartParams(threadId, [new TurnInputText(prompt)]), Context.JsonRpcRequestTurnStartParams);

    public static string TurnInterrupt(long id, string threadId, string turnId) =>
        Request(id, "turn/interrupt", new TurnInterruptParams(threadId, turnId), Context.JsonRpcRequestTurnInterruptParams);

    public static string ApprovalDecision(JsonElement id, string decision) =>
        JsonSerializer.Serialize(
            new JsonRpcResult<ApprovalDecisionResult>(id, new ApprovalDecisionResult(decision)),
            Context.JsonRpcResultApprovalDecisionResult);

    public static string Error(JsonElement id, int code, string message) =>
        JsonSerializer.Serialize(
            new JsonRpcErrorResponse(id, new JsonRpcError { Code = code, Message = message }),
            Context.JsonRpcErrorResponse);

    public static string CommandJson(string command) =>
        JsonSerializer.Serialize(new CommandInput(command), Context.CommandInput);

    private static ThreadParams ThreadParams(
        string cwd,
        string mode,
        string? threadId,
        bool conciseResponses,
        bool compactCommandOutput)
    {
        var (sandbox, approvalPolicy) = CodexModes.Map(mode);
        return new ThreadParams(
            threadId,
            cwd,
            sandbox,
            approvalPolicy,
            AgentOptimizations.BuildInstructions(conciseResponses, compactCommandOutput));
    }

    private static string Request<TParams>(
        long id,
        string method,
        TParams parameters,
        JsonTypeInfo<JsonRpcRequest<TParams>> typeInfo) =>
        JsonSerializer.Serialize(new JsonRpcRequest<TParams>(id, method, parameters), typeInfo);
}
