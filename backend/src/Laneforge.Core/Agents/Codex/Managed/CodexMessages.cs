using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Codex.Protocol.Requests;
using Laneforge.Core.Agents.Json;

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

    public static string HooksList(long id, string cwd) =>
        Request(id, "hooks/list", new HooksListParams([cwd]), Context.JsonRpcRequestHooksListParams);

    public static string RateLimitsRead(long id) =>
        Request(id, "account/rateLimits/read", new RateLimitsReadParams(true), Context.JsonRpcRequestRateLimitsReadParams);

    public static string ThreadStart(
        long id,
        string cwd,
        string mode,
        string? instructions = null) =>
        Request(
            id,
            "thread/start",
            ThreadParams(cwd, mode, null, instructions),
            Context.JsonRpcRequestThreadParams);

    public static string ThreadResume(
        long id,
        string cwd,
        string mode,
        string threadId,
        string? instructions = null) =>
        Request(
            id,
            "thread/resume",
            ThreadParams(cwd, mode, threadId, instructions),
            Context.JsonRpcRequestThreadParams);

    public static string ThreadFork(
        long id,
        string cwd,
        string mode,
        string threadId,
        string? instructions = null) =>
        Request(
            id,
            "thread/fork",
            ThreadParams(cwd, mode, threadId, instructions),
            Context.JsonRpcRequestThreadParams);

    public static string TurnStart(long id, string threadId, string prompt) =>
        TurnStart(id, threadId, prompt, []);

    public static string TurnStart(long id, string threadId, string prompt, IReadOnlyList<string> imagePaths) =>
        Request(
            id,
            "turn/start",
            new TurnStartParams(
                threadId,
                [
                    .. prompt.Length == 0 && imagePaths.Count > 0 ? Array.Empty<TurnInput>() : [new TurnInputText(prompt)],
                    .. imagePaths.Select(path => new TurnInputLocalImage(path))
                ]),
            Context.JsonRpcRequestTurnStartParams);

    public static string ThreadDelete(long id, string threadId) =>
        Request(id, "thread/delete", new ThreadDeleteParams(threadId), Context.JsonRpcRequestThreadDeleteParams);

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
        string? instructions)
    {
        var (sandbox, approvalPolicy) = CodexModes.Map(mode);
        return new ThreadParams(
            threadId,
            cwd,
            sandbox,
            approvalPolicy,
            instructions);
    }

    private static string Request<TParams>(
        long id,
        string method,
        TParams parameters,
        JsonTypeInfo<JsonRpcRequest<TParams>> typeInfo) =>
        JsonSerializer.Serialize(new JsonRpcRequest<TParams>(id, method, parameters), typeInfo);
}
