using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(RolloutItemCompleted), "item_completed")]
[JsonDerivedType(typeof(RolloutTokenCount), "token_count")]
[JsonDerivedType(typeof(RolloutTaskStarted), "task_started")]
[JsonDerivedType(typeof(RolloutTaskComplete), "task_complete")]
[JsonDerivedType(typeof(RolloutTurnAborted), "turn_aborted")]
[JsonDerivedType(typeof(RolloutPatchApplyEnd), "patch_apply_end")]
[JsonDerivedType(typeof(RolloutWebSearchEnd), "web_search_end")]
[JsonDerivedType(typeof(RolloutMcpToolCallEnd), "mcp_tool_call_end")]
internal record RolloutEventMsg;
