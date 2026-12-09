using System.Text.Json.Serialization;

namespace Laneforge.Core.Agents.Codex.Protocol.Rollout;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(RolloutMessageItem), "message")]
[JsonDerivedType(typeof(RolloutFunctionCall), "function_call")]
[JsonDerivedType(typeof(RolloutFunctionCallOutput), "function_call_output")]
[JsonDerivedType(typeof(RolloutCustomToolCall), "custom_tool_call")]
[JsonDerivedType(typeof(RolloutCustomToolCallOutput), "custom_tool_call_output")]
[JsonDerivedType(typeof(RolloutImageGenerationCall), "image_generation_call")]
internal record RolloutResponseItem;
