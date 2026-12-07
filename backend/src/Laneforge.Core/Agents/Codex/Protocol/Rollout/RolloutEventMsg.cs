using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(RolloutItemCompleted), "item_completed")]
[JsonDerivedType(typeof(RolloutTokenCount), "token_count")]
[JsonDerivedType(typeof(RolloutTaskComplete), "task_complete")]
internal record RolloutEventMsg;
