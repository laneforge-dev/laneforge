using System.Text.Json.Serialization;
using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Codex.Protocol.Hooks;
using Laneforge.Agents.Codex.Protocol.Items;
using Laneforge.Agents.Codex.Protocol.Notifications;
using Laneforge.Agents.Codex.Protocol.Plugins;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Codex.Protocol.Responses;
using Laneforge.Agents.Codex.Protocol.Rollout;

namespace Laneforge.Agents.Codex.Parsing;

[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(InitializeParams))]
[JsonSerializable(typeof(ThreadParams))]
[JsonSerializable(typeof(TurnStartParams))]
[JsonSerializable(typeof(TurnInterruptParams))]
[JsonSerializable(typeof(ThreadDeleteParams))]
[JsonSerializable(typeof(AccountReadParams))]
[JsonSerializable(typeof(HooksListParams))]
[JsonSerializable(typeof(RateLimitsReadParams))]
[JsonSerializable(typeof(ModelListParams))]
[JsonSerializable(typeof(ModelListResult))]
[JsonSerializable(typeof(ThreadResumeLiveParams))]
[JsonSerializable(typeof(ThreadUnsubscribeParams))]
[JsonSerializable(typeof(ThreadLoadedListResult))]
[JsonSerializable(typeof(HooksListResult))]
[JsonSerializable(typeof(ConfigBatchWriteParams))]
[JsonSerializable(typeof(DaemonVersionJson))]
[JsonSerializable(typeof(CodexPluginList))]
[JsonSerializable(typeof(CodexHookPayloadJson))]
[JsonSerializable(typeof(RateLimitsReadResult))]
[JsonSerializable(typeof(RateLimitsUpdatedNotification))]
[JsonSerializable(typeof(CodexCommandApprovalRequest))]
[JsonSerializable(typeof(CodexFileChangeApprovalRequest))]
[JsonSerializable(typeof(ThreadStartResult))]
[JsonSerializable(typeof(AccountReadResult))]
[JsonSerializable(typeof(TurnStartedNotification))]
[JsonSerializable(typeof(TurnCompletedNotification))]
[JsonSerializable(typeof(ItemCompletedNotification))]
[JsonSerializable(typeof(ItemStartedNotification))]
[JsonSerializable(typeof(ThreadTokenUsageUpdatedNotification))]
[JsonSerializable(typeof(ErrorNotification))]
[JsonSerializable(typeof(CodexError))]
[JsonSerializable(typeof(CodexThreadItem))]
[JsonSerializable(typeof(IReadOnlyList<FileChange>))]
[JsonSerializable(typeof(CodexRolloutLine))]
internal sealed partial class CodexJsonContext : JsonSerializerContext;
