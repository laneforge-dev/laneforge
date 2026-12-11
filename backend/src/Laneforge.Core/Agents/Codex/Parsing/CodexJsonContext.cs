using System.Text.Json.Serialization;
using Laneforge.Core.Agents.Codex.Protocol.Items;
using Laneforge.Core.Agents.Codex.Protocol.JsonRpc;
using Laneforge.Core.Agents.Codex.Protocol.Notifications;
using Laneforge.Core.Agents.Codex.Protocol.Requests;
using Laneforge.Core.Agents.Codex.Protocol.Responses;
using Laneforge.Core.Agents.Codex.Protocol.Rollout;

namespace Laneforge.Core.Agents.Json;

[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(JsonRpcMessage))]
[JsonSerializable(typeof(JsonRpcNotification))]
[JsonSerializable(typeof(JsonRpcRequest<InitializeParams>))]
[JsonSerializable(typeof(JsonRpcRequest<ThreadParams>))]
[JsonSerializable(typeof(JsonRpcRequest<TurnStartParams>))]
[JsonSerializable(typeof(JsonRpcRequest<TurnInterruptParams>))]
[JsonSerializable(typeof(JsonRpcRequest<ThreadDeleteParams>))]
[JsonSerializable(typeof(JsonRpcRequest<AccountReadParams>))]
[JsonSerializable(typeof(JsonRpcRequest<HooksListParams>))]
[JsonSerializable(typeof(JsonRpcRequest<RateLimitsReadParams>))]
[JsonSerializable(typeof(RateLimitsReadResult))]
[JsonSerializable(typeof(RateLimitsUpdatedNotification))]
[JsonSerializable(typeof(JsonRpcResult<ApprovalDecisionResult>))]
[JsonSerializable(typeof(CodexCommandApprovalRequest))]
[JsonSerializable(typeof(CodexFileChangeApprovalRequest))]
[JsonSerializable(typeof(JsonRpcErrorResponse))]
[JsonSerializable(typeof(CommandInput))]
[JsonSerializable(typeof(ThreadStartResult))]
[JsonSerializable(typeof(AccountReadResult))]
[JsonSerializable(typeof(TurnStartedNotification))]
[JsonSerializable(typeof(TurnCompletedNotification))]
[JsonSerializable(typeof(ItemCompletedNotification))]
[JsonSerializable(typeof(ItemStartedNotification))]
[JsonSerializable(typeof(ThreadTokenUsageUpdatedNotification))]
[JsonSerializable(typeof(ErrorNotification))]
[JsonSerializable(typeof(CodexThreadItem))]
[JsonSerializable(typeof(IReadOnlyList<FileChange>))]
[JsonSerializable(typeof(CodexRolloutLine))]
internal sealed partial class CodexJsonContext : JsonSerializerContext;
